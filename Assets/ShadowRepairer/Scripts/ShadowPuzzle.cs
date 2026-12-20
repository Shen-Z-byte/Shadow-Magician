using UnityEngine;
using UnityEngine.EventSystems;

namespace ShadowRepairer
{
    public sealed class ShadowPuzzle : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Level
        {
            public GameObject root;
            public RotatablePiece[] pieces;
            public Texture2D target;
            [Range(0.5f, 1f)] public float threshold = 0.90f;
        }

        public Camera mainCamera;
        public StarWhaleRig whale;
        public bool AtWhale => LevelIndex == 4;
        private const float EyeTime = .20f;
        private int lampMoves;
        private Vector2 eyeDelta;
        private bool movingEye;
        private Vector3 paperPosition, paperScale;
        public Light projector;
        private const float RailRadius = .30f;
        private const float SendOff = .85f;
        private float transitionLead;
        private int sailTurns;
        public Level[] levels;
        public LayerMask selectable;
        public ShadowMaskSampler sampler;
        public WorkshopHud hud;
        public UnlockSequence unlock;
        public AudioSource sounds;
        public AudioClip ratchet, slide;
        private int towerMoves;
        [Min(0f)] public float holdSeconds = 0.35f;
        [Min(0.05f)] public float turnSeconds = 0.16f;

        public enum Phase { Waiting, Playing, Turning, Unlocking, Complete, ConfigurationError }
        public Phase State { get; private set; }
        public MaskScore Score { get; private set; }
        public int Selected { get; private set; }
        public int LevelIndex { get; private set; }
        public Level CurrentLevel => levels[LevelIndex];
        public bool IsTransitioning { get; private set; }

        private const float FadeOut = 0.32f;
        private const float FadeIn = 0.46f;
        private float transitionTime;
        private RotatablePiece turningPiece;
        private float elapsed;
        private int revision;
        private float defaultFov;
        private Vector3 workshopPosition;
        private Quaternion workshopRotation;
        private float previousAspect;
        private bool hasSample;
        private MaskScore sampledScore;

        private void Start()
        {
            defaultFov = mainCamera.fieldOfView;
            workshopPosition = mainCamera.transform.position;
            workshopRotation = mainCamera.transform.rotation;
            paperPosition = unlock.panel.transform.position;
            paperScale = unlock.panel.transform.localScale;
            FitViewport();
            hud.Initialize(sampler, SelectPiece, Rotate, Restart, Continue, MoveView);
            sampler.Scored += ReceiveScore;
            if (levels == null || levels.Length == 0)
            {
                State = Phase.ConfigurationError;
                hud.ShowError("请重新打开 Workshop 场景并检查关卡配置");
                return;
            }
            LoadLevel(0);
        }

        private void OnDestroy()
        {
            if (sampler != null)
                sampler.Scored -= ReceiveScore;
        }

        private void FitViewport()
        {
            float aspect = mainCamera.aspect;
            if (Mathf.Approximately(previousAspect, aspect))
                return;

            previousAspect = aspect;
            if (AtWhale) { whale.FitWindow(mainCamera); return; }
            // Preserve enough horizontal space for all four pedestals in a narrower window.
            float height = Mathf.Tan((LevelIndex == 3 ? 34f : defaultFov) * Mathf.Deg2Rad * 0.5f);
            mainCamera.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(height * Mathf.Max(1f, 1.65f / aspect));
        }

        public void Continue()
        {
            if (State != Phase.Complete || IsTransitioning)
                return;

            IsTransitioning = true;
            transitionTime = 0f;
            transitionLead = LevelIndex >= 1 && LevelIndex <= 3 ? SendOff : 0f;
            hud.BeginTransition();
        }

        private void AdvanceTransition()
        {
            if (transitionLead > 0f)
            {
                transitionLead = Mathf.Max(0f, transitionLead - Time.deltaTime);
                unlock.Depart(1f - transitionLead / SendOff);
                return;
            }
            float previousTime = transitionTime;
            transitionTime += Time.deltaTime;
            if (previousTime < FadeOut && transitionTime >= FadeOut)
            {
                // Replace both the casters and the scoring reference behind a fully opaque frame.
                transitionTime = FadeOut;
                LoadLevel((LevelIndex + 1) % levels.Length);
            }
            if (AtWhale && transitionTime >= FadeOut)
                whale.FitWindow(mainCamera,Mathf.SmoothStep(0,1,(transitionTime-FadeOut)/FadeIn));
            float opacity = transitionTime < FadeOut ? transitionTime / FadeOut :
                1f - (transitionTime - FadeOut) / FadeIn;
            hud.SetFade(Mathf.SmoothStep(0f, 1f, opacity));
            IsTransitioning = opacity > 0f;
        }

        private void LoadLevel(int index)
        {
            LevelIndex = index;
            mainCamera.ResetProjectionMatrix();
            unlock.panel.transform.position = AtWhale ? new Vector3(0,2.5f,4) : paperPosition;
            unlock.panel.transform.localScale = AtWhale ? new Vector3(3,3,1) : paperScale;
            // Keep the far end of the reef clear of the paper without moving the point light.
            mainCamera.transform.SetPositionAndRotation(index == 3 ? new Vector3(7.9f,4.35f,-2.2f) : workshopPosition,
                index == 3 ? Quaternion.Euler(11,-58,0) : workshopRotation);
            previousAspect = 0;
            FitViewport();
            for (int i = 0; i < levels.Length; i++)
                levels[i].root.SetActive(i == index);

            sampler.SetTarget(CurrentLevel.target);
            unlock.SetLevel(index, CurrentLevel.target, sampler.ScoreMask);
            hud.SetLevel(index, CurrentLevel.pieces);
            hud.SetThreshold(CurrentLevel.threshold);
            ResetPose();
        }

        public void Restart()
        {
            if (!IsTransitioning && levels != null && levels.Length > 0)
                ResetPose();
        }

        private void ResetPose()
        {
            revision++;
            hasSample = false;
            elapsed = 0f;
            Score = default;
            sounds.Stop();
            unlock.ResetSequence();
            hud.SetComplete(false);
            turningPiece = null;
            foreach (RotatablePiece piece in CurrentLevel.pieces)
                piece.SetStep(piece.initialStep);

            movingEye = false;
            sailTurns = towerMoves = lampMoves = 0;
            if (AtWhale)
            {
                whale.SetView(Vector2Int.zero);
                whale.FitWindow(mainCamera);
                hud.ShowEye(whale.Position, 0);
            }
            hud.ReefHint(false);
            UpdateLight();
            State = Phase.Waiting;
            Highlight(0);
            if (!sampler.IsReady)
            {
                State = Phase.ConfigurationError;
                hud.ShowError("请检查目标遮罩和投影相机");
                return;
            }

            hud.ShowError(null);
            hud.SetAdjusting();
            sampler.RequestSample(revision);
        }

        // The wheel's eccentric pin drives both the real lamp and the silhouette camera.
        // Project the fixed screen edges onto the near plane instead of rotating the camera.
        private void UpdateLight()
        {
            if (AtWhale)
            {
                var lamp = CurrentLevel.pieces[3].transform.position;
                projector.transform.position = lamp;
                StarWhaleRig.Frustum(sampler.maskCamera,lamp,5,2,2);
                return;
            }
            bool moving = LevelIndex == 2;
            float pin = moving ? (CurrentLevel.pieces[0].transform.localRotation * Vector3.right).y : 0f;
            float x = RailRadius * pin;
            var camera = sampler.maskCamera;
            var centre = unlock.panel.transform.position;
            Vector3 source = camera.transform.position;
            source.x = centre.x + x;
            camera.transform.position = source;
            projector.transform.position = source;
            if (!moving)
            {
                camera.ResetProjectionMatrix();
                return;
            }
            var size = unlock.panel.transform.lossyScale * .5f;
            float near = camera.nearClipPlane;
            float k = near / (centre.z - source.z);
            camera.projectionMatrix = Matrix4x4.Frustum((-size.x-x)*k, (size.x-x)*k,
                -size.y*k, size.y*k, near, camera.farClipPlane);
            hud.ShowLamp(pin);
        }

        public void SelectPiece(int index)
        {
            if (IsTransitioning || State == Phase.Turning || State == Phase.Unlocking || State == Phase.Complete ||
                State == Phase.ConfigurationError || index < 0 || index >= CurrentLevel.pieces.Length)
                return;

            Highlight(index);
        }

        private void Highlight(int index)
        {
            var pieces = CurrentLevel.pieces;
            Selected = index;
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].SetSelected(i == Selected);
            hud.SetSelection(Selected);
            if (AtWhale) unlock.SelectWhalePart(Selected);
        }

        public void MoveView(Vector2Int change)
        {
            if (!AtWhale || IsTransitioning || (State != Phase.Playing && State != Phase.Waiting) ||
                !whale.BeginMove(change)) return;
            movingEye = true;
            eyeDelta = change;
            revision++;
            hasSample = false;
            elapsed = 0f;
            turningPiece = null;
            State = Phase.Turning;
            hud.SetAdjusting();
            sounds.PlayOneShot(slide,.65f);
        }

        private void FinishMove()
        {
            movingEye = false;
            State = Phase.Waiting;
            sampler.RequestSample(revision);
        }

        public void Rotate(int direction)
        {
            if (IsTransitioning || (State != Phase.Playing && State != Phase.Waiting) || Mathf.Abs(direction) != 1)
                return;

            if (!CurrentLevel.pieces[Selected].CanMove(direction))
                return;
            revision++;
            hasSample = false;
            elapsed = 0f;
            State = Phase.Turning;
            turningPiece = CurrentLevel.pieces[Selected];
            turningPiece.BeginTurn(direction);
            if (AtWhale && turningPiece.IsLamp)
                hud.ShowEye(whale.Position, ++lampMoves);
            if (LevelIndex == 2)
            {
                if (Selected == 0)
                {
                    sailTurns = 0;
                    hud.MoonHint(false);
                }
                else if (++sailTurns == 12 && Mathf.Abs(projector.transform.position.x) > .1f)
                    hud.MoonHint(true);
            }
            if (LevelIndex == 3)
            {
                if (Selected == 2)
                {
                    towerMoves = 0;
                    hud.ReefHint(false);
                }
                else if (Selected == 1 && ++towerMoves >= 10 && CurrentLevel.pieces[2].Step > 3)
                    hud.ReefHint(true);
            }
            hud.SetAdjusting();
            sounds.PlayOneShot(turningPiece.Slides || turningPiece.IsLamp ? slide : ratchet);
        }

        // UI writes are deferred until Update so rendering callbacks only publish results.
        private void ReceiveScore(int sampledRevision, MaskScore score)
        {
            if (sampledRevision == revision && State == Phase.Waiting)
            {
                sampledScore = score;
                hasSample = true;
            }
        }

        private void Update()
        {
            FitViewport();
            // Publish the new mask while fading in, but wait for the curtain to clear before input.
            if (hasSample)
            {
                hasSample = false;
                Score = sampledScore;
                hud.SetScore(Score);
                State = Phase.Playing;
                elapsed = 0f;
            }
            if (IsTransitioning)
            {
                AdvanceTransition();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F1))
                hud.ToggleDebug();
            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
                return;
            }

            if (State == Phase.Unlocking)
            {
                if (unlock.Advance(Time.deltaTime))
                {
                    State = Phase.Complete;
                    hud.SetComplete(true);
                }
                return;
            }
            if (State == Phase.Complete)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    Continue();
                return;
            }
            if (State == Phase.ConfigurationError)
                return;

            ReadControls();
            if (State == Phase.Turning)
            {
                elapsed += Time.deltaTime;
                if (movingEye)
                {
                    whale.AnimateView(elapsed / EyeTime);
                    unlock.StarTrail(eyeDelta*Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/EyeTime)));
                    whale.FitWindow(mainCamera);
                    hud.ShowEye(whale.Position,lampMoves);
                    if (elapsed >= EyeTime)
                    {
                        if (whale.Aligned) sounds.PlayOneShot(whale.align);
                        FinishMove();
                    }
                    return;
                }
                turningPiece.AnimateTurn(elapsed / turnSeconds);
                if (AtWhale)
                {
                    if (turningPiece.IsLamp) UpdateLight();
                    hud.ShowInstruments();
                }
                if (LevelIndex == 3)
                {
                    hud.ShowPosition();
                    if (turningPiece.Slides)
                        unlock.SlideRim(Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / turnSeconds)));
                }
                if (LevelIndex == 2 && turningPiece == CurrentLevel.pieces[0])
                    UpdateLight();
                if (elapsed >= turnSeconds) FinishMove();
                return;
            }

            if (State == Phase.Playing && Score.IoU >= CurrentLevel.threshold)
            {
                elapsed += Time.deltaTime;
                if (elapsed >= holdSeconds)
                {
                    State = Phase.Unlocking;
                    CurrentLevel.pieces[Selected].SetSelected(false);
                    hud.BeginUnlock();
                    unlock.Begin();
                }
            }
        }

        private void ReadControls()
        {
            if (Input.GetMouseButtonDown(0) &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
                if (AtWhale) SelectPiece(whale.Pick(ray,projector.transform.position,Selected,sampler));
                else if (Physics.Raycast(ray, out RaycastHit hit, 50f, selectable))
                {
                    var piece = hit.collider.GetComponentInParent<RotatablePiece>();
                    SelectPiece(System.Array.IndexOf(CurrentLevel.pieces, piece));
                }
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectPiece(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectPiece(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectPiece(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectPiece(3);
            if (AtWhale)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) MoveView(Vector2Int.left);
                if (Input.GetKeyDown(KeyCode.RightArrow)) MoveView(Vector2Int.right);
                if (Input.GetKeyDown(KeyCode.DownArrow)) MoveView(Vector2Int.down);
                if (Input.GetKeyDown(KeyCode.UpArrow)) MoveView(Vector2Int.up);
                if (CurrentLevel.pieces[Selected].IsLamp)
                {
                    if (Input.GetKeyDown(KeyCode.A)) Rotate(-1);
                    if (Input.GetKeyDown(KeyCode.D)) Rotate(1);
                    return;
                }
            }
            bool slides = CurrentLevel.pieces[Selected].Slides;
            if (Input.GetKeyDown(slides ? KeyCode.S : KeyCode.Q)) Rotate(-1);
            if (Input.GetKeyDown(slides ? KeyCode.W : KeyCode.E)) Rotate(1);
        }
    }
}

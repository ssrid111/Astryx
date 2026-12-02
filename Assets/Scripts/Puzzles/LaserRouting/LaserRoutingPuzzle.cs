using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =============================================================================
// LaserRoutingPuzzle
// Author: Hamitha Viyyapu
//
// Level 5 (finale). The reactor is melting down and the rescue pod needs power.
//   - Turn the floor mirrors (E) to bounce the reactor beam into the pod's
//     power coupling under the exit, and keep it there while the pod charges.
//   - The blob always comes out in the finale (other levels only summon it
//     on a GHOST spin) and blocks the beam when it gets in the way. It can be
//     ended for good by venting it out of the airlock (AirlockTrap).
//   - At 50% the reactor SHIFTS: the beam now fires from the other wall, so
//     the route has to be rebuilt to finish charging.
//   - Meltdown countdown: at zero the reactor SURGES (oxygen vents and two
//     mirrors get knocked around), then the countdown restarts.
//   - EQUIPMENT FAILURE locks the mirrors; HINT makes wrong mirrors glow.
//   - Fully charged: the pod door opens. Board it to escape.
// Runs after AstryxUI so the objective line shows the meltdown status.
// =============================================================================
[DefaultExecutionOrder(1000)]
public class LaserRoutingPuzzle : MonoBehaviour
{
    [Header("Room")]
    [SerializeField] private FateEffectController fate;
    [SerializeField] private PlayerInventory      player;
    [SerializeField] private BlobAlienController  alien;
    [SerializeField] private AstryxUI             roomUI;
    [SerializeField] private ExitDoor             exitDoor;
    [SerializeField] private TMP_Text             objective;
    [SerializeField] private Button               restartButton;

    [Header("Grid")]
    [SerializeField] private Vector2      origin  = new Vector2(-4.8f, -2.15f);  // world position of cell (0,0)
    [SerializeField] private Vector2      spacing = new Vector2(1.6f, 1.15f);
    [SerializeField] private Vector2Int   gridSize = new Vector2Int(7, 4);
    [SerializeField] private Vector2Int   receiverCell = new Vector2Int(3, 3);
    [SerializeField] private Rect         roomBounds = new Rect(-6.1f, -3.0f, 12.2f, 5.6f);
    [SerializeField] private LaserMirror[] mirrors;

    [Header("Reactors")]
    [SerializeField] private Transform      reactorA;                  // phase 1, left wall
    [SerializeField] private Vector2Int     entryA = new Vector2Int(0, 1);
    [SerializeField] private Vector2Int     directionA = Vector2Int.right;
    [SerializeField] private Transform      reactorB;                  // phase 2, right wall
    [SerializeField] private Vector2Int     entryB = new Vector2Int(6, 2);
    [SerializeField] private Vector2Int     directionB = Vector2Int.left;
    [SerializeField] private SpriteRenderer reactorACore, reactorBCore;
    [SerializeField] private Transform      receiver;
    [SerializeField] private SpriteRenderer chargeFill;
    [SerializeField] private float          chargeFillWidth = 1.2f;
    [SerializeField] private TextMeshPro    chargeLabel;
    [SerializeField] private float          receiverInset = 0.24f;   // beam stops at the coupling's bottom edge

    [Header("Beam")]
    [SerializeField] private Sprite         beamSprite;
    [SerializeField] private Transform      beamRoot;
    [SerializeField] private Transform      impact;
    [SerializeField] private Color          beamCore = new Color(1f, 0.96f, 0.85f);
    [SerializeField] private Color          beamGlow = new Color(1f, 0.42f, 0.2f, 0.45f);
    [SerializeField] private float          blobBlockRadius = 0.5f;
    [SerializeField] private float          summonBlobAfter = 20f;   // seconds of play before the blob comes out

    [Header("Charge")]
    [SerializeField] private float secondsPerHalf  = 4f;    // steady beam time for 0 -> 50% and 50 -> 100%
    [SerializeField] private float decayPerSecond  = 0.05f;

    [Header("Meltdown")]
    [SerializeField] private float          firstCountdown  = 90f;
    [SerializeField] private float          surgeCountdown  = 45f;
    [SerializeField] private float          surgeOxygenLoss = 12f;
    [SerializeField] private int            surgeFlips      = 2;
    [SerializeField] private float          alarmBelow      = 15f;
    [SerializeField] private SpriteRenderer alarmOverlay;
    [SerializeField] private SpriteRenderer flashOverlay;
    [SerializeField] private TextMeshPro    banner;

    [Header("Hint (one value per mirror, true = /)")]
    [SerializeField] private bool[] phaseOneSolution;
    [SerializeField] private bool[] phaseTwoSolution;

    [Header("Feel")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   rotateClip, shiftClip, surgeClip, alarmClip, chargedClip, doorClip, launchClip;
    [SerializeField] private AudioSource alarmAudio;
    [SerializeField] private AudioClip beamClip;
    [SerializeField] private CameraShake cameraShake;
    private bool beamSoundStarted;
    private float nextRotateSound, nextBeamSound;

    private const int PoolSize = 24;
    private readonly List<SpriteRenderer> cores = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> glows = new List<SpriteRenderer>();
    private readonly System.Random random = new System.Random();

    private LaserGrid grid;
    private readonly Dictionary<Vector2Int, bool> layout = new Dictionary<Vector2Int, bool>();
    private int   phase = 1;
    private float charge;              // 0..1
    private float countdown;
    private float nextAlarm;
    private float bannerUntil;
    private bool  beamOnReceiver;
    private bool  blobBlocking;
    private bool  podReady;
    private bool  launched;
    private float playTime;
    private bool  blobSummoned;
    private bool  blobWarningShown;
    private bool  blobGone;            // vented out of the airlock

    public int   Phase    => phase;
    public float Charge   => charge;
    public bool  PodReady => podReady;
    public bool  MirrorsActive => !podReady && fate != null && !fate.IsPaused && fate.Oxygen > 0f;

    private void OnEnable()
    {
        if (alien != null) alien.Appeared += ShowBlobWarning;
    }

    private void OnDisable()
    {
        if (alien != null) alien.Appeared -= ShowBlobWarning;
        if (alarmAudio != null) alarmAudio.Stop();
    }

    private void Awake()
    {
        grid = new LaserGrid(gridSize.x, gridSize.y, receiverCell);
        countdown = firstCountdown;
        for (int i = 0; i < PoolSize; i++)
        {
            glows.Add(MakeSegment("Beam Glow", 6));
            cores.Add(MakeSegment("Beam Core", 7));
        }
        if (alarmOverlay != null) alarmOverlay.color = Clear(alarmOverlay.color);
        if (flashOverlay != null) flashOverlay.color = Clear(flashOverlay.color);
        if (banner != null) banner.gameObject.SetActive(false);
        SetReactorColors();
    }

    private void Start()
    {
        if (restartButton != null) restartButton.onClick.AddListener(RestartLevel);
    }

    private SpriteRenderer MakeSegment(string name, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(beamRoot != null ? beamRoot : transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = beamSprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    // ---- mirrors ---------------------------------------------------------

    public void Rotate(LaserMirror mirror)
    {
        if (mirror == null || !MirrorsActive) return;
        if (fate.EquipmentFailed)
        {
            mirror.Flash(new Color(0.45f, 0.45f, 0.5f), 0.4f);
            Debug.Log("[LASER] EQUIPMENT FAILURE -> the mirrors are jammed.");
            return;
        }
        mirror.SetSlash(!mirror.Slash);
        if (Time.unscaledTime >= nextRotateSound)
        {
            Play(rotateClip);
            nextRotateSound = Time.unscaledTime + Mathf.Max(.18f, rotateClip != null ? rotateClip.length : 0f);
        }
    }

    public LaserMirror ClosestMirror(Vector3 position)
    {
        LaserMirror best = null;
        float bestDistance = float.MaxValue;
        foreach (LaserMirror mirror in mirrors)
        {
            if (mirror == null) continue;
            float d = ((Vector2)(mirror.transform.position - position)).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = mirror; }
        }
        return best;
    }

    // ---- main loop -------------------------------------------------------

    private void Update()
    {
        bool paused = fate == null || fate.IsPaused || fate.Oxygen <= 0f;

        bool beamRunning = !paused && !podReady;
        if (beamRunning && !beamSoundStarted) PlayBeamSound();
        beamSoundStarted = beamRunning;
        LaserGrid.Result trace = TraceBeam();
        List<Vector3> points = BeamPoints(trace, out beamOnReceiver, out blobBlocking);
        DrawBeam(points);
        UpdateHints();

        if (!paused && !podReady)
        {
            SummonBlobWhenDue();
            UpdateCharge();
            UpdateCountdown();
        }
        UpdateAlarm(paused);
        UpdateReceiver();

        if (exitDoor != null && exitDoor.IsDemoCompleted && !launched) StartCoroutine(Launch());
        if (banner != null && banner.gameObject.activeSelf && Time.time > bannerUntil) banner.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (objective == null || (exitDoor != null && exitDoor.IsDemoCompleted)) return;
        int pod = Mathf.FloorToInt(charge * 100f);
        if (podReady)
            objective.text = "Pod charged! Walk to the open escape pod.";
        else if (blobBlocking)
            objective.text = $"The blob is blocking the beam! Lure it away, or into the airlock. Pod {pod}%";
        else
            objective.text = $"Meltdown {Mathf.FloorToInt(countdown / 60f)}:{Mathf.FloorToInt(countdown % 60f):00}. " +
                             $"Turn mirrors (E) to beam the reactor into the pod. Pod {pod}%";
    }

    private LaserGrid.Result TraceBeam()
    {
        layout.Clear();
        foreach (LaserMirror mirror in mirrors)
            if (mirror != null) layout[mirror.Cell] = mirror.Slash;
        return phase == 1 ? grid.Trace(layout, entryA, directionA) : grid.Trace(layout, entryB, directionB);
    }

    private Vector3 CellToWorld(Vector2Int cell) =>
        new Vector3(origin.x + cell.x * spacing.x, origin.y + cell.y * spacing.y, 0f);

    // Reactor -> every cell the beam crosses -> receiver or wall. Stops at the blob.
    private List<Vector3> BeamPoints(LaserGrid.Result trace, out bool onReceiver, out bool blocked)
    {
        var points = new List<Vector3>();
        Transform reactor = phase == 1 ? reactorA : reactorB;
        if (reactor != null) points.Add(reactor.position);
        foreach (Vector2Int cell in trace.Cells) points.Add(CellToWorld(cell));

        onReceiver = trace.ReachesReceiver && receiver != null;
        if (onReceiver) points.Add(receiver.position + Vector3.down * receiverInset);
        else if (trace.Cells.Count > 0) points.Add(WallPoint(points[points.Count - 1], trace.ExitDirection));
        RemoveStraightPoints(points);

        blocked = false;
        if (alien != null && alien.isActiveAndEnabled && alien.GetComponent<SpriteRenderer>().enabled)
        {
            Vector2 blob = alien.transform.position;
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1];
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(blob - a, ab) / ab.sqrMagnitude) : 0f;
                Vector2 closest = a + ab * t;
                if ((blob - closest).sqrMagnitude > blobBlockRadius * blobBlockRadius) continue;

                Vector2 stop = closest - ab.normalized * blobBlockRadius * 0.6f;
                if (Vector2.Dot(stop - a, ab) < 0f) stop = a;
                points.RemoveRange(i + 1, points.Count - i - 1);
                points.Add(stop);
                blocked = true;
                onReceiver = false;
                break;
            }
        }
        return points;
    }

    // Keep only the corners so the beam is drawn as long straight runs.
    private static void RemoveStraightPoints(List<Vector3> points)
    {
        for (int i = points.Count - 2; i > 0; i--)
        {
            Vector3 a = points[i] - points[i - 1], b = points[i + 1] - points[i];
            if (Mathf.Abs(a.x * b.y - a.y * b.x) < 0.0001f && Vector3.Dot(a, b) > 0f) points.RemoveAt(i);
        }
    }

    private Vector3 WallPoint(Vector3 from, Vector2Int direction)
    {
        float x = direction.x > 0 ? roomBounds.xMax : direction.x < 0 ? roomBounds.xMin : from.x;
        float y = direction.y > 0 ? roomBounds.yMax : direction.y < 0 ? roomBounds.yMin : from.y;
        return new Vector3(x, y, 0f);
    }

    private void DrawBeam(List<Vector3> points)
    {
        float flicker = 1f + 0.18f * Mathf.Sin(Time.time * 30f) + 0.08f * Mathf.Sin(Time.time * 53f);
        for (int i = 0; i < PoolSize; i++)
        {
            bool on = i < points.Count - 1;
            cores[i].enabled = glows[i].enabled = on;
            if (!on) continue;
            Place(cores[i], points[i], points[i + 1], 0.09f, beamCore);
            Place(glows[i], points[i], points[i + 1], 0.32f * flicker, beamGlow);
        }

        if (impact != null) impact.gameObject.SetActive(points.Count > 1 && !beamOnReceiver);
        if (impact != null && impact.gameObject.activeSelf)
        {
            impact.position = points[points.Count - 1];
            impact.localRotation = Quaternion.Euler(0f, 0f, Time.time * 360f);
            impact.localScale = Vector3.one * (0.35f + 0.08f * Mathf.Sin(Time.time * 25f));
        }
    }

    private static void Place(SpriteRenderer sr, Vector3 a, Vector3 b, float width, Color color)
    {
        Vector3 d = b - a;
        sr.transform.position = (a + b) * 0.5f;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        sr.size = new Vector2(d.magnitude + width, width);
        sr.color = color;
    }

    // ---- charge, phases, meltdown ---------------------------------------

    private void UpdateCharge()
    {
        float floor = phase == 1 ? 0f : 0.5f;   // a finished phase is never lost
        if (beamOnReceiver) charge += Time.deltaTime * 0.5f / Mathf.Max(0.1f, secondsPerHalf);
        else                charge = Mathf.Max(floor, charge - decayPerSecond * Time.deltaTime);

        if (phase == 1 && charge >= 0.5f) ShiftReactor();
        else if (phase == 2 && charge >= 1f) PodCharged();
    }

    private void SummonBlobWhenDue()
    {
        playTime += Time.deltaTime;
        if (blobSummoned || blobGone || alien == null || playTime < summonBlobAfter) return;
        blobSummoned = true;
        if (!alien.gameObject.activeSelf) alien.Summon();
        Debug.Log("[LASER] The blob came out to hunt during the meltdown.");
    }

    private void ShowBlobWarning()
    {
        blobSummoned = true;
        if (blobWarningShown || roomUI == null) return;
        blobWarningShown = roomUI.TryOpenAcknowledgment();
    }

    // AirlockTrap -> the blob was vented into space; it never comes back.
    public void BlobEjected() => blobGone = true;

    private void ShiftReactor()
    {
        phase = 2;
        charge = 0.5f;
        SetReactorColors();
        Play(shiftClip);
        PlayBeamSound();
        if (cameraShake != null) cameraShake.Shake(0.35f, 0.8f);
        StartCoroutine(Flash(flashOverlay, new Color(1f, 0.35f, 0.25f), 0.45f, 0.6f));
        ShowBanner("REACTOR SHIFT!\n<size=55%>The beam now fires from the other wall</size>", 3f);
        Debug.Log("[LASER] Pod at 50% -> the reactor shifted to the right wall.");
    }

    private void PodCharged()
    {
        podReady = true;
        charge = 1f;
        Play(chargedClip);
        Play(doorClip);
        if (exitDoor != null) exitDoor.Open();
        if (alien != null) alien.Retreat();
        if (fate != null)
        {
            fate.ClearEffects();
            fate.AddOxygen(20f);
        }
        foreach (LaserMirror mirror in mirrors) if (mirror != null) mirror.Flash(new Color(0.45f, 1f, 0.6f), 1.2f);
        ShowBanner("POD CHARGED!\n<size=55%>Run to the escape pod</size>", 3f);
        Debug.Log("[LASER] Pod fully charged -> escape pod door open.");
    }

    private void UpdateCountdown()
    {
        countdown -= Time.deltaTime;
        if (countdown > 0f) return;

        countdown = surgeCountdown;
        Play(surgeClip);
        if (cameraShake != null) cameraShake.Shake(0.4f, 0.9f);
        StartCoroutine(Flash(flashOverlay, new Color(1f, 0.25f, 0.2f), 0.55f, 0.7f));
        if (fate != null) fate.AddOxygen(-surgeOxygenLoss);

        var pool = new List<LaserMirror>(mirrors);
        for (int i = 0; i < surgeFlips && pool.Count > 0; i++)
        {
            int pick = random.Next(pool.Count);
            pool[pick].SetSlash(!pool[pick].Slash);
            pool[pick].Flash(new Color(1f, 0.35f, 0.35f), 1f);
            pool.RemoveAt(pick);
        }
        ShowBanner($"REACTOR SURGE!\n<size=55%>-{surgeOxygenLoss:0}% oxygen, mirrors knocked loose</size>", 2.5f);
        Debug.Log($"[LASER] Meltdown surge -> -{surgeOxygenLoss:0}% oxygen and {surgeFlips} mirrors flipped.");
    }

    private void UpdateAlarm(bool paused)
    {
        if (alarmOverlay == null) return;
        bool alarm = !podReady && !paused && countdown <= alarmBelow;
        float a = alarm ? 0.12f + 0.12f * Mathf.Sin(Time.time * 8f) : 0f;
        Color c = alarmOverlay.color; c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 2f); alarmOverlay.color = c;

        // A ten-second alarm must not be retriggered every three seconds.
        // Low oxygen takes priority if the shared UI is already sounding its alarm.
        if (alarmAudio != null)
        {
            bool audible = alarm && fate.Oxygen > 25f;
            if (audible && !alarmAudio.isPlaying) alarmAudio.Play();
            else if (!audible && alarmAudio.isPlaying) alarmAudio.Stop();
        }
        else if (alarm && Time.time >= nextAlarm)
        {
            Play(alarmClip);
            nextAlarm = Time.time + Mathf.Max(3f, alarmClip != null ? alarmClip.length : 0f);
        }
    }

    private void UpdateReceiver()
    {
        if (chargeFill != null)
        {
            chargeFill.size = new Vector2(Mathf.Max(0.01f, chargeFillWidth * charge), chargeFill.size.y);
            chargeFill.transform.localPosition = new Vector3(-chargeFillWidth * 0.5f * (1f - charge), chargeFill.transform.localPosition.y, 0f);
            chargeFill.color = podReady ? new Color(0.45f, 1f, 0.6f)
                : beamOnReceiver ? Color.Lerp(new Color(1f, 0.6f, 0.2f), Color.white, (Mathf.Sin(Time.time * 12f) + 1f) * 0.25f)
                : new Color(1f, 0.6f, 0.2f);
        }
        if (chargeLabel != null)
            chargeLabel.text = podReady ? "POD READY" : $"POD POWER {Mathf.FloorToInt(charge * 100f)}%";
    }

    private void UpdateHints()
    {
        bool[] target = phase == 1 ? phaseOneSolution : phaseTwoSolution;
        bool show = fate != null && fate.HintActive && !podReady && target != null && target.Length == mirrors.Length;

        HashSet<Vector2Int> route = null;
        if (show)
        {
            var solved = new Dictionary<Vector2Int, bool>();
            for (int i = 0; i < mirrors.Length; i++) solved[mirrors[i].Cell] = target[i];
            route = new HashSet<Vector2Int>(phase == 1 ? grid.Trace(solved, entryA, directionA).Cells
                                                        : grid.Trace(solved, entryB, directionB).Cells);
        }
        for (int i = 0; i < mirrors.Length; i++)
            mirrors[i].SetHinted(show && route.Contains(mirrors[i].Cell) && mirrors[i].Slash != target[i]);
    }

    private void SetReactorColors()
    {
        Color live = new Color(1f, 0.5f, 0.2f), dead = new Color(0.25f, 0.27f, 0.35f);
        if (reactorACore != null) reactorACore.color = phase == 1 ? live : dead;
        if (reactorBCore != null) reactorBCore.color = phase == 2 ? live : dead;
    }

    // ---- launch ----------------------------------------------------------

    private IEnumerator Launch()
    {
        launched = true;
        Play(launchClip);
        if (cameraShake != null) cameraShake.Shake(0.5f, 1.4f);
        foreach (var sr in cores) sr.enabled = false;
        foreach (var sr in glows) sr.enabled = false;
        enabled = false;   // stop the beam and meltdown loop
        yield return Flash(flashOverlay, Color.white, 1f, 1.6f);
        Debug.Log("[LASER] Escape pod launched. Astryx escaped!");
    }

    private IEnumerator Flash(SpriteRenderer overlay, Color color, float peak, float seconds)
    {
        if (overlay == null) yield break;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            color.a = peak * (1f - t / seconds);
            overlay.color = color;
            yield return null;
        }
        overlay.color = Clear(color);
    }

    public void ShowBanner(string text, float seconds)
    {
        if (banner == null) return;
        banner.text = text;
        banner.gameObject.SetActive(true);
        bannerUntil = Time.time + seconds;
    }

    private static Color Clear(Color c) { c.a = 0f; return c; }

    private void PlayBeamSound()
    {
        if (Time.unscaledTime < nextBeamSound) return;
        Play(beamClip);
        nextBeamSound = Time.unscaledTime + (beamClip != null ? beamClip.length : .2f);
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    public void RestartLevel() => SceneManager.LoadScene(gameObject.scene.name);
}

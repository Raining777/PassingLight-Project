using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(ExitFlower))]
public class ExitClam : MonoBehaviour
{
    [SerializeField] private Sprite painting;
    [SerializeField] private Texture2D closedPainting;
    [SerializeField] private Shader paintingShader;
    private Material paintedMaterial;

    [Header("Parts")]
    [SerializeField] private Transform topHinge;
    [SerializeField] private Collider2D blocker;
    [FormerlySerializedAs("tunnelGlow")]
    [SerializeField] private SpriteRenderer mouth;
    [Tooltip("One pearl: every seed's light flies into it and it grows brighter. Several pearls: one light each.")]
    [SerializeField] private SpriteRenderer[] pearls = new SpriteRenderer[1];
    [Tooltip("How many lights open the clam when the scene has no LevelProgress (testing only).")]
    [SerializeField] private int lightsWithoutProgress = 3;

    [Header("Placeholder look (turn off when E's art is in)")]
    [Tooltip("Draws a ribbed, scalloped shell and shiny pearls at runtime instead of plain circles.")]
    [SerializeField] private bool buildPlaceholderShells = true;
    [SerializeField] private SpriteRenderer topShell;
    [SerializeField] private SpriteRenderer bottomShell;

    [Header("Light flying from the player")]
    [Tooltip("The LightOrb prefab. Left empty, the pearls light up at once.")]
    [SerializeField] private LightOrb sparkPrefab;
    [Tooltip("How close the player has to come before the lights fly over (tiles).")]
    [SerializeField] private float deliverRadius = 3.5f;
    [SerializeField] private float sparkInterval = 0.4f;
    [SerializeField] private float sparkTime = 0.7f;

    [Header("Glow around the whole clam once every pearl is lit")]
    [SerializeField] private float clamGlowSize = 5f;
    [SerializeField] private float clamGlowAlpha = 0.3f;
    [SerializeField] private Color clamGlowColor = new Color(1f, 0.95f, 0.8f, 1f);
    [SerializeField] private float openAfterGlow = 0.8f;

    [Header("Opening")]
    [SerializeField] private float openLift = 0.9f;
    [Tooltip("How much the top shell flattens as it opens, so it looks tilted back.")]
    [SerializeField] private float openTilt = 0.3f;
    [SerializeField] private float openTime = 1.4f;
    [SerializeField] private Color mouthColor = new Color(0.03f, 0.03f, 0.08f, 1f);
    [SerializeField] private Color mouthRimColor = new Color(0.32f, 0.24f, 0.36f, 1f);

    [Header("Pearl slots")]
    [SerializeField] private Color pearlEmpty = new Color(0.35f, 0.4f, 0.5f, 1f);
    [SerializeField] private Color pearlLit = new Color(1f, 0.95f, 0.8f, 1f);
    [SerializeField] private float pearlPop = 0.35f;

    [Header("Glow around lit pearls (placeholder; E can replace it)")]
    [SerializeField] private bool buildGlow = true;
    [SerializeField] private float glowSize = 3f;
    [SerializeField] private float glowAlpha = 0.35f;
    [SerializeField] private float glowBreathe = 0.15f;
    [SerializeField] private int glowSortingOffset = -1;

    [Header("Testing")]
    [Tooltip("Prints what the clam sees to the Console. Turn off when it works.")]
    [SerializeField] private bool debugLog = true;
    private float debugTimer;

    [Header("Swallowing the player")]
    [SerializeField] private bool closeBehindPlayer = true;
    [Tooltip("How dark the player gets inside the clam (0 = not at all, 1 = gone).")]
    [SerializeField] private float sinkDarkness = 0.7f;
    [SerializeField] private float sinkTime = 0.5f;
    [SerializeField] private float closeDelay = 0.6f;

    private static Sprite softSprite;
    private static Sprite shellSprite;
    private static Sprite pearlSprite;

    private LevelProgress progress;
    private readonly List<LightOrb> sparks = new List<LightOrb>();
    private Transform player;
    private Collider2D playerCollider;
    private float sparkTimer;
    private SpriteRenderer clamGlow;
    private float clamGlowAmount;
    private float openDelay = -1f;
    private int litPearls;
    private int sparksOnTheWay;
    private float openAmount;
    private float target;
    private float closeTimer = -1f;
    private bool closedBehindPlayer;
    private Vector3 hingeBase;
    private Vector3 hingeScale;
    private Vector3 mouthScale;
    private Vector3 mouthBase;
    private SpriteRenderer mouthShade;
    private float sinkAmount;
    private bool swallowing;
    private SpriteRenderer[] playerRenderers;
    private Vector3[] pearlScales;
    private float[] pearlPopTimers;
    private SpriteRenderer[] glows;
    private float[] glowAmounts;

    private void Awake()
    {
        if (painting && paintingShader)
        {
            topShell.enabled = bottomShell.enabled = mouth.enabled = false;
            var shell = new GameObject("Painted Clam").AddComponent<SpriteRenderer>();
            shell.transform.SetParent(transform, false);
            shell.transform.localPosition = Vector3.up * 0.27f;
            shell.sprite = painting;
            paintedMaterial = new Material(paintingShader);
            paintedMaterial.SetTexture("_ClosedTex", closedPainting);
            shell.sharedMaterial = paintedMaterial;
            pearls[0].enabled = false;
            pearls[0].transform.localPosition = Vector3.up * -0.19f;
            pearls[0].sortingOrder = 2;
        }
        if (topHinge != null) { hingeBase = topHinge.localPosition; hingeScale = topHinge.localScale; }
        if (mouth != null)
        {
            mouthScale = mouth.transform.localScale;
            mouthBase = mouth.transform.localPosition;
            if (buildPlaceholderShells)
            {
                mouth.sprite = MouthSprite(mouthColor, mouthRimColor);
                mouth.color = Color.white;
            }
            else
            {
                mouth.color = mouthColor;
            }
            GameObject shade = new GameObject("MouthShade");
            shade.transform.SetParent(mouth.transform, false);
            mouthShade = shade.AddComponent<SpriteRenderer>();
            mouthShade.sprite = paintedMaterial ? MouthSprite(Color.white, Color.white) : mouth.sprite;
            mouthShade.color = new Color(mouthColor.r, mouthColor.g, mouthColor.b, 0f);
        }

        if (buildPlaceholderShells)
        {
            if (topShell != null) topShell.sprite = ShellSprite();
            if (bottomShell != null) { bottomShell.sprite = ShellSprite(); bottomShell.flipY = true; }
            foreach (SpriteRenderer pearl in pearls)
            {
                if (pearl != null) pearl.sprite = PearlSprite();
            }
        }

        pearlScales = new Vector3[pearls.Length];
        pearlPopTimers = new float[pearls.Length];
        glows = new SpriteRenderer[pearls.Length];
        glowAmounts = new float[pearls.Length];

        for (int i = 0; i < pearls.Length; i++)
        {
            if (pearls[i] == null) continue;
            pearlScales[i] = pearls[i].transform.localScale;
            if (buildGlow) glows[i] = MakeGlow(pearls[i]);
        }

        GameObject glowObject = new GameObject("ClamGlow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localScale = Vector3.one * clamGlowSize;
        clamGlow = glowObject.AddComponent<SpriteRenderer>();
        clamGlow.sprite = SoftSprite();
        clamGlow.sortingOrder = -2;
        clamGlow.color = new Color(clamGlowColor.r, clamGlowColor.g, clamGlowColor.b, 0f);
    }

    private void Start()
    {
        progress = LevelProgress.Current;
        if (progress != null) progress.SeedCountChanged += OnSeedCountChanged;

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCollider = p.GetComponent<Collider2D>();
            playerRenderers = p.GetComponentsInChildren<SpriteRenderer>();
            int top = 0;
            foreach (SpriteRenderer r in playerRenderers) top = Mathf.Max(top, r.sortingOrder);
            if (mouthShade != null) mouthShade.sortingOrder = top + 1;
        }

        if (debugLog)
            Debug.Log($"[ExitClam] Start: LevelProgress {(progress != null ? "found" : "MISSING")}, " +
                      $"player {(player != null ? "found" : "MISSING (tag must be Player)")}, " +
                      $"pearls {pearls.Length}, spark prefab {(sparkPrefab != null ? "set" : "empty")}", this);

        litPearls = 0;
        UpdatePearlColours();
        target = 0f;
        openAmount = 0f;
        Apply();
    }

    private void OnDestroy()
    {
        if (paintedMaterial) Destroy(paintedMaterial);
        if (progress != null) progress.SeedCountChanged -= OnSeedCountChanged;
    }


    private void TryDeliver(float dt)
    {
        if (progress == null || player == null) return;
        if (sparkTimer > 0f) { sparkTimer -= dt; return; }

        int waiting = Mathf.Min(progress.SeedCount, Capacity()) - litPearls - sparksOnTheWay;

        Vector2 centre = transform.position;
        Vector2 nearest = playerCollider != null ? playerCollider.ClosestPoint(centre) : (Vector2)player.position;
        float distance = Vector2.Distance(centre, nearest);
        if (debugLog)
        {
            debugTimer -= dt;
            if (debugTimer <= 0f)
            {
                debugTimer = 1f;
                Debug.Log($"[ExitClam] seeds {progress.SeedCount}, pearls lit {litPearls}, distance to player {distance:0.0} (needs {deliverRadius})", this);
            }
        }
        if (waiting <= 0 || distance > deliverRadius) return;

        int slot = PearlFor(litPearls + sparksOnTheWay);
        sparkTimer = sparkInterval;
        if (sparkPrefab == null || slot >= pearls.Length || pearls[slot] == null) { LightPearl(); return; }

        Transform pearl = pearls[slot].transform;
        Transform from = player;
        Collider2D fromCollider = playerCollider;
        LightOrb spark = Instantiate(sparkPrefab, from.position, Quaternion.identity);
        sparks.Add(spark);
        sparksOnTheWay++;
        spark.Launch(
            () => fromCollider != null ? fromCollider.bounds.center : from.position,
            () => pearl.position,
            sparkTime,
            () =>
            {
                sparks.Remove(spark);
                sparksOnTheWay = Mathf.Max(0, sparksOnTheWay - 1);
                LightPearl();
            });
    }

    private void LightPearl()
    {
        litPearls = Mathf.Min(litPearls + 1, Capacity());
        int i = PearlFor(litPearls - 1);
        if (i >= 0 && i < pearls.Length) pearlPopTimers[i] = 0.35f;
        UpdatePearlColours();
        UpdateTarget();
    }

    private void OnSeedCountChanged(int current, int required)
    {
        if (current >= litPearls + sparksOnTheWay) return;

        foreach (LightOrb spark in sparks)
        {
            if (spark != null) spark.Cancel();
        }
        sparks.Clear();
        sparksOnTheWay = 0;
        litPearls = Mathf.Clamp(current, 0, Capacity());
        closeTimer = -1f;
        closedBehindPlayer = false;
        swallowing = false;
        ShowPlayer();
        UpdatePearlColours();
        UpdateTarget();
    }

    private void UpdateTarget()
    {
        bool complete = AllLit();
        if (!complete) { target = 0f; openDelay = -1f; }
        else if (target < 1f && openDelay < 0f) openDelay = openAfterGlow;
    }

    private bool AllLit()
    {
        return litPearls >= Capacity();
    }

    private int Needed()
    {
        return Mathf.Max(1, progress != null ? progress.RequiredSeeds : lightsWithoutProgress);
    }

    private bool OnePearl => pearls.Length == 1;

    private int Capacity()
    {
        return OnePearl ? Needed() : Mathf.Min(Needed(), pearls.Length);
    }

    private int PearlFor(int light)
    {
        return OnePearl ? 0 : light;
    }

    private float PearlLevel(int i)
    {
        if (OnePearl) return Mathf.Clamp01(litPearls / (float)Needed());
        return i < litPearls ? 1f : 0f;
    }

    private void UpdatePearlColours()
    {
        for (int i = 0; i < pearls.Length; i++)
        {
            if (pearls[i] != null) pearls[i].color = Color.Lerp(pearlEmpty, pearlLit, PearlLevel(i));
        }
    }


    private void Update()
    {
        float dt = Time.deltaTime;

        TryDeliver(dt);

        if (openDelay >= 0f)
        {
            openDelay -= dt;
            if (openDelay < 0f && AllLit()) target = 1f;
        }

        if (clamGlow != null)
        {
            clamGlowAmount = Mathf.MoveTowards(clamGlowAmount, AllLit() ? 1f : 0f, dt / 0.8f);
            float breathe = 1f + Mathf.Sin(Time.time * 1.2f) * 0.12f;
            Color g = clamGlowColor;
            g.a = clamGlowAlpha * clamGlowAmount * breathe;
            clamGlow.color = g;
        }

        if (closeTimer >= 0f)
        {
            closeTimer -= dt;
            if (closeTimer < 0f) { target = 0f; closedBehindPlayer = true; Invoke(nameof(HidePlayer), openTime * 0.7f); }
        }

        openAmount = Mathf.MoveTowards(openAmount, target, dt / Mathf.Max(0.01f, openTime));

        sinkAmount = Mathf.MoveTowards(sinkAmount, swallowing ? 1f : 0f, dt / Mathf.Max(0.01f, sinkTime));
        if (mouthShade != null)
        {
            Color c = mouthColor;
            c.a = sinkDarkness * sinkAmount;
            mouthShade.color = c;
        }

        for (int i = 0; i < pearls.Length; i++)
        {
            if (pearls[i] == null) continue;

            if (pearlPopTimers[i] > 0f)
            {
                pearlPopTimers[i] -= dt;
                float t = 1f - Mathf.Clamp01(pearlPopTimers[i] / 0.35f);
                pearls[i].transform.localScale = pearlScales[i] * (1f + Mathf.Sin(t * Mathf.PI) * pearlPop);
            }

            if (glows[i] != null)
            {
                glowAmounts[i] = Mathf.MoveTowards(glowAmounts[i], PearlLevel(i), dt / 0.6f);
                float breathe = 1f + Mathf.Sin(Time.time * 1.6f + i) * glowBreathe;
                Color c = pearlLit;
                c.a = glowAlpha * glowAmounts[i] * breathe;
                glows[i].color = c;
            }
        }

        Apply();
    }

    private void Apply()
    {
        float eased = Mathf.SmoothStep(0f, 1f, openAmount);

        if (paintedMaterial)
        {
            paintedMaterial.SetFloat("_Open", eased);
            paintedMaterial.SetFloat("_Light", PearlLevel(0));
            paintedMaterial.SetFloat("_Pulse", Mathf.Sin(Mathf.PI * Mathf.Clamp01(pearlPopTimers[0] / 0.35f)));
        }

        if (topHinge != null)
        {
            topHinge.localRotation = Quaternion.identity;
            topHinge.localPosition = hingeBase + Vector3.up * (openLift * eased);
            topHinge.localScale = new Vector3(hingeScale.x, hingeScale.y * (1f - openTilt * eased), hingeScale.z);
        }

        if (mouth != null)
        {
            mouth.transform.localScale = new Vector3(mouthScale.x, mouthScale.y * eased, mouthScale.z);
            float meet = topHinge != null ? hingeBase.y : mouthBase.y;
            mouth.transform.localPosition = new Vector3(mouthBase.x, meet + openLift * eased * 0.5f, mouthBase.z);
        }

        if (blocker != null) blocker.enabled = eased < 0.6f && !closedBehindPlayer;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (target < 1f || !other.CompareTag("Player")) return;
        swallowing = true;
        if (closeBehindPlayer) closeTimer = closeDelay;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        swallowing = false;
        ShowPlayer();
    }

    private void HidePlayer()
    {
        if (!closedBehindPlayer || playerRenderers == null) return;
        foreach (SpriteRenderer r in playerRenderers)
        {
            if (r != null) r.enabled = false;
        }
    }

    private void ShowPlayer()
    {
        CancelInvoke(nameof(HidePlayer));
        if (playerRenderers == null) return;
        foreach (SpriteRenderer r in playerRenderers)
        {
            if (r != null) r.enabled = true;
        }
    }


    private SpriteRenderer MakeGlow(SpriteRenderer pearl)
    {
        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(pearl.transform, false);
        glow.transform.localScale = Vector3.one * glowSize;
        SpriteRenderer r = glow.AddComponent<SpriteRenderer>();
        r.sprite = SoftSprite();
        r.sortingLayerID = pearl.sortingLayerID;
        r.sortingOrder = pearl.sortingOrder + glowSortingOffset;
        r.color = new Color(pearlLit.r, pearlLit.g, pearlLit.b, 0f);
        return r;
    }

    private static Sprite ShellSprite()
    {
        if (shellSprite != null) return shellSprite;
        const int w = 160, h = 90;
        const int ribs = 9;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;
                float v = (y + 0.5f) / h * (h * 2f / w);
                float r = Mathf.Sqrt(u * u + v * v);
                float angle = Mathf.Atan2(v, u);
                float scallop = 1f - 0.05f * Mathf.Abs(Mathf.Sin(angle * ribs));
                float edge = Mathf.Clamp01((scallop - r) * 40f);
                if (edge <= 0f) { pixels[y * w + x] = Color.clear; continue; }

                float rib = 0.82f + 0.18f * Mathf.Abs(Mathf.Cos(angle * ribs));
                float rim = Mathf.Lerp(0.85f, 1f, r);
                float shade = rib * rim;
                pixels[y * w + x] = new Color(shade, shade, shade, edge);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        shellSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), w);
        return shellSprite;
    }

    private static Sprite PearlSprite()
    {
        if (pearlSprite != null) return pearlSprite;
        const int size = 48;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        float half = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x - half) / half, (y - half) / half);
                float r = p.magnitude;
                float edge = Mathf.Clamp01((1f - r) * 12f);
                float body = Mathf.Lerp(1f, 0.75f, r * r);
                float shine = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(-0.35f, 0.4f)) / 0.35f);
                float c = Mathf.Clamp01(body + shine * 0.5f);
                pixels[y * size + x] = new Color(c, c, c, edge);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        pearlSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return pearlSprite;
    }

    private static Sprite MouthSprite(Color deep, Color rim)
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = x / (size - 1f) * 2f - 1f;
                float ny = y / (size - 1f) * 2f - 1f;
                float edge = Mathf.Max(Mathf.Abs(nx) * 0.9f, Mathf.Abs(ny) * 0.8f);
                float depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - edge) / 0.6f));
                Color c = Color.Lerp(rim, deep, depth);
                c = Color.Lerp(c, rim, Mathf.Clamp01(ny) * 0.25f * (1f - depth));
                float side = Mathf.Abs(nx);
                c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((side - 0.7f) / 0.3f));
                pixels[y * size + x] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite SoftSprite()
    {
        if (softSprite != null) return softSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        float half = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01(1f - r);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
            }
        tex.SetPixels(pixels);
        tex.Apply();
        softSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return softSprite;
    }
}

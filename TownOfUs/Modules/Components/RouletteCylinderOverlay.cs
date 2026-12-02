using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Attributes;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.Components;

/// <summary>
/// Local-only revolver cylinder shown to the Russian Roulette while a pull resolves. Purely visual: the outcome is
/// rolled before and only displayed here. Never networked.
/// </summary>
[RegisterInIl2Cpp]
public sealed class RouletteCylinderOverlay(nint cppPtr) : MonoBehaviour(cppPtr)
{
    private const float SpinSeconds = 1.5f;
    private const float HoldSeconds = 0.4f;
    private const int ChamberCount = 6;
    private const float ChamberRadius = 0.75f;

    private static Sprite? _discSprite;
    private static RouletteCylinderOverlay? _current;

    private enum Chamber
    {
        Empty,
        Kill,
        Suicide
    }

    /// <summary>
    /// True while an overlay is on screen.
    /// </summary>
    public static bool IsPlaying => _current != null && _current;

    /// <summary>
    /// Shows the cylinder for the given outcome. <paramref name="onFinished"/> runs once the cylinder has stopped;
    /// if a meeting starts first (or the overlay is destroyed) it is NOT run and <paramref name="onDiscarded"/>
    /// runs instead.
    /// </summary>
    [HideFromIl2Cpp]
    public static void Play(int killBullets, RouletteOutcome outcome, Action onFinished, Action? onDiscarded = null)
    {
        if (!HudManager.Instance || IsPlaying)
        {
            onDiscarded?.Invoke();
            return;
        }

        var go = new GameObject("RouletteCylinderOverlay");
        go.transform.SetParent(HudManager.Instance.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -50f);
        go.layer = LayerMask.NameToLayer("UI");

        RouletteCylinderOverlay overlay;
        int resultIndex;
        try
        {
            overlay = go.AddComponent<RouletteCylinderOverlay>();
            _current = overlay;
            resultIndex = overlay.Build(killBullets, outcome);
        }
        catch (Exception e)
        {
            // The caller keeps its button locked until it hears back.
            Error($"RouletteCylinderOverlay - Could not build the cylinder: {e}");
            _current = null;
            Destroy(go);
            onDiscarded?.Invoke();
            return;
        }

        Coroutines.Start(overlay.CoSpin(resultIndex, onFinished, onDiscarded));
    }

    [HideFromIl2Cpp]
    private static Sprite GetDiscSprite()
    {
        if (_discSprite != null && _discSprite)
        {
            return _discSprite;
        }

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        var px = new Color[size * size];
        var center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        var radius = size / 2f - 1f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var d = Vector2.Distance(new Vector2(x, y), center);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f));
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        _discSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        _discSprite.hideFlags = HideFlags.HideAndDontSave;
        return _discSprite;
    }

    [HideFromIl2Cpp]
    private static void AddDisc(Transform parent, string name, Vector2 pos, float diameter, Color color, int order)
    {
        var go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(diameter, diameter, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetDiscSprite();
        sr.color = color;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = order;
    }

    /// <summary>
    /// Builds the cylinder and returns the index of the chamber that must stop at 12 o'clock.
    /// </summary>
    [HideFromIl2Cpp]
    private int Build(int killBullets, RouletteOutcome outcome)
    {
        // A blank result needs an empty chamber, so 5 kills + 1 suicide is impossible for it.
        var kills = Math.Clamp(killBullets, 1, outcome == RouletteOutcome.Blank ? ChamberCount - 2 : ChamberCount - 1);

        var chambers = new Chamber[ChamberCount];
        var resultIndex = Random.Range(0, ChamberCount);
        var others = new List<int>();
        for (var i = 0; i < ChamberCount; i++)
        {
            if (i != resultIndex)
            {
                others.Add(i);
            }
        }

        for (var i = others.Count - 1; i > 0; i--)
        {
            var j = Random.Range(0, i + 1);
            (others[i], others[j]) = (others[j], others[i]);
        }

        var remainingKills = kills;
        var needSuicide = true;
        switch (outcome)
        {
            case RouletteOutcome.KillTarget:
                chambers[resultIndex] = Chamber.Kill;
                remainingKills--;
                break;
            case RouletteOutcome.Suicide:
                chambers[resultIndex] = Chamber.Suicide;
                needSuicide = false;
                break;
        }

        foreach (var idx in others)
        {
            if (needSuicide)
            {
                chambers[idx] = Chamber.Suicide;
                needSuicide = false;
            }
            else if (remainingKills > 0)
            {
                chambers[idx] = Chamber.Kill;
                remainingKills--;
            }
        }

        var root = new GameObject("Cylinder");
        root.layer = LayerMask.NameToLayer("UI");
        root.transform.SetParent(transform, false);

        AddDisc(root.transform, "Body", Vector2.zero, 2.2f, new Color(0.45f, 0.45f, 0.45f, 1f), 100);
        AddDisc(root.transform, "Hub", Vector2.zero, 0.3f, new Color(0.25f, 0.25f, 0.25f, 1f), 101);

        for (var i = 0; i < ChamberCount; i++)
        {
            var rad = i * 60f * Mathf.Deg2Rad;
            var pos = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * ChamberRadius;
            AddDisc(root.transform, $"Chamber{i}", pos, 0.55f, new Color(0.2f, 0.2f, 0.2f, 1f), 102);
            switch (chambers[i])
            {
                case Chamber.Kill:
                    AddDisc(root.transform, $"Bullet{i}", pos, 0.38f, new Color(0.85f, 0.1f, 0.1f, 1f), 103);
                    break;
                case Chamber.Suicide:
                    AddDisc(root.transform, $"Bullet{i}", pos, 0.38f, Color.black, 103);
                    break;
            }
        }

        // Fixed marker at 12 o'clock showing the landing chamber.
        AddDisc(transform, "Marker", new Vector2(0f, 1.3f), 0.2f, Color.white, 104);

        return resultIndex;
    }

    [HideFromIl2Cpp]
    private static bool MeetingStarted()
    {
        return MeetingHud.Instance || ExileController.Instance;
    }

    [HideFromIl2Cpp]
    private IEnumerator CoSpin(int resultIndex, Action onFinished, Action? onDiscarded)
    {
        var root = transform.Find("Cylinder");
        // Rotating the cylinder counter-clockwise by the chamber's clockwise angle brings it to the top.
        var total = 360f * 3f + resultIndex * 60f;
        var elapsed = 0f;
        var finished = false;

        while (true)
        {
            yield return null;

            // Checked after the yield: the overlay (HUD) may have been destroyed, or a meeting started.
            if (!this || !gameObject || !root || MeetingStarted())
            {
                break;
            }

            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / SpinSeconds);
            var eased = 1f - Mathf.Pow(1f - t, 3f);
            root.localRotation = Quaternion.Euler(0f, 0f, total * eased);

            if (elapsed >= SpinSeconds + HoldSeconds)
            {
                finished = true;
                break;
            }
        }

        if (this && gameObject)
        {
            Destroy(gameObject);
        }

        if (_current == this)
        {
            _current = null;
        }

        if (finished && !MeetingStarted())
        {
            onFinished();
        }
        else
        {
            onDiscarded?.Invoke();
        }
    }
}

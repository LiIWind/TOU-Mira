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

    // Chamber centres measured in the cylinder art, clockwise from 12 o'clock, as a share of the sprite's width.
    private static readonly Vector2[] ChamberPositions =
    [
        new(0f, 0.2821f),
        new(0.2583f, 0.1383f),
        new(0.2579f, -0.1513f),
        new(-0.0008f, -0.28f),
        new(-0.2596f, -0.1508f),
        new(-0.26f, 0.1383f)
    ];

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
    public static void Play(int killBullets, int suicideBullets, RouletteOutcome outcome, Action onFinished,
        Action? onDiscarded = null)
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
            resultIndex = overlay.Build(killBullets, suicideBullets, outcome);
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
    private static Transform AddSprite(Transform parent, string name, Vector2 pos, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = order;
        return go.transform;
    }

    /// <summary>
    /// Builds the cylinder and returns the index of the chamber that must stop at 12 o'clock.
    /// </summary>
    [HideFromIl2Cpp]
    private int Build(int killBullets, int suicideBullets, RouletteOutcome outcome)
    {
        // The landing chamber must hold the outcome, and a blank needs an empty chamber.
        var suicides = Math.Clamp(suicideBullets, outcome == RouletteOutcome.Suicide ? 1 : 0, ChamberCount - 1);
        var kills = Math.Clamp(killBullets, outcome == RouletteOutcome.KillTarget ? 1 : 0,
            ChamberCount - suicides - (outcome == RouletteOutcome.Blank ? 1 : 0));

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
        var remainingSuicides = suicides;
        switch (outcome)
        {
            case RouletteOutcome.KillTarget:
                chambers[resultIndex] = Chamber.Kill;
                remainingKills--;
                break;
            case RouletteOutcome.Suicide:
                chambers[resultIndex] = Chamber.Suicide;
                remainingSuicides--;
                break;
        }

        foreach (var idx in others)
        {
            if (remainingSuicides > 0)
            {
                chambers[idx] = Chamber.Suicide;
                remainingSuicides--;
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

        AddSprite(root.transform, "Body", Vector2.zero, RouletteAssets.Cylinder.LoadAsset(), 100);

        for (var i = 0; i < ChamberCount; i++)
        {
            if (chambers[i] == Chamber.Empty)
            {
                continue;
            }

            var sprite = chambers[i] == Chamber.Kill ? RouletteAssets.BulletKill : RouletteAssets.BulletSuicide;
            var bullet = AddSprite(root.transform, $"Bullet{i}", ChamberPositions[i] * RouletteAssets.CylinderSize,
                sprite.LoadAsset(), 101);

            // Upright once this chamber has turned to 12 o'clock.
            bullet.localRotation = Quaternion.Euler(0f, 0f, -60f * i);
        }

        // Fixed pointer above the landing chamber.
        AddSprite(transform, "Pointer", new Vector2(0f, 1.72f), RouletteAssets.LandingArrow.LoadAsset(), 102);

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

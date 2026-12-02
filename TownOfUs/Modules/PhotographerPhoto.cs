using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// A single subject captured on a Photographer photo. Colour and name are the DISPLAYED appearance at capture time.
/// DisplayedColorId is -1 when the colour is not a palette colour (camouflage grey, odd body tint); ExactColor is used then.
/// </summary>
public sealed record PhotoSubject(byte PlayerId, int DisplayedColorId, string DisplayedName, Vector2 Position, bool IsBody, Color? ExactColor = null);

/// <summary>
/// A snapshot taken by the Photographer. Local only; never synced.
/// </summary>
public sealed record PhotographerPhoto(SystemTypes? Room, float TakenAt, List<PhotoSubject> Subjects);

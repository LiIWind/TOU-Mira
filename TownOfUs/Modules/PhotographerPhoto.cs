using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// A single subject captured on a Photographer photo. Colour and name are the DISPLAYED appearance at capture time.
/// </summary>
public sealed record PhotoSubject(byte PlayerId, int DisplayedColorId, string DisplayedName, Vector2 Position, bool IsBody);

/// <summary>
/// A snapshot taken by the Photographer. Local only; never synced.
/// </summary>
public sealed record PhotographerPhoto(SystemTypes? Room, float TakenAt, List<PhotoSubject> Subjects);

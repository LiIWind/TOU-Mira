namespace TownOfUs.Modules.LilWindRoles;

/// <summary>The Sniper's shot without any game types, so it can be tested outside the game.</summary>
public static class SniperGeometry
{
    /// <summary>Long enough to cross any map; the bullet goes through walls and players.</summary>
    public const float ShotLength = 200f;

    /// <summary>
    /// Whether a point lies on the ray from the origin in the given direction, within the radius.
    /// The direction does not need to be normalized; a zero direction hits nothing; points behind the origin miss.
    /// </summary>
    public static bool IsHit(float originX, float originY, float dirX, float dirY, float pointX, float pointY,
        float radius)
    {
        var lengthSq = dirX * dirX + dirY * dirY;
        if (lengthSq < 1e-8f)
        {
            return false;
        }

        var toX = pointX - originX;
        var toY = pointY - originY;
        var along = (toX * dirX + toY * dirY) / lengthSq;
        if (along < 0f)
        {
            return false;
        }

        var offX = toX - dirX * along;
        var offY = toY - dirY * along;
        return offX * offX + offY * offY <= radius * radius;
    }
}

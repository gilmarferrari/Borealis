using System.Collections.Generic;
using UnityEngine;

public struct PlatformGenerationPlan
{
    public float Width;
    public float Height;
    public float CenterDistance;
    public float Difficulty;
    public int Tier;
}

public sealed class PlatformGenerationDirector
{
    private readonly float[] _lanes = { -3.2f, -1.9f, -0.6f };
    private int _flatRun;

    public PlatformGenerationPlan CreateNext(float currentY, float previousWidth, float scrollSpeed, float jumpForce, float gravityScale, float playerHalfWidth, float spawnAhead, int score)
    {
        var progress = Mathf.Clamp01(score / 50f);
        var difficulty = Mathf.Clamp01(0.12f + progress * 0.78f + Random.Range(-0.08f, 0.1f));
        var width = Mathf.Clamp(Mathf.Lerp(12f, 6.5f, difficulty) * Random.Range(0.92f, 1.08f), 6f, 12.5f);
        var gravity = Mathf.Max(0.1f, Physics2D.gravity.magnitude * Mathf.Max(1f, gravityScale));
        var maxRise = jumpForce * jumpForce / (2f * gravity);
        var currentTier = FindNearestTier(currentY);
        var candidates = new List<int>();

        for (var tier = 0; tier < _lanes.Length; tier++)
        {
            if (Mathf.Abs(tier - currentTier) > 1)
            {
                continue;
            }

            var heightChange = _lanes[tier] - currentY;
            var discriminant = jumpForce * jumpForce - 2f * gravity * heightChange;
            if (discriminant >= 0.25f && heightChange <= maxRise - 0.2f)
            {
                candidates.Add(tier);
            }
        }

        var nextTier = ChooseTier(candidates, currentTier, difficulty);
        _flatRun = nextTier == currentTier ? _flatRun + 1 : 0;
        var nextY = _lanes[nextTier];
        var verticalChange = nextY - currentY;
        var landingTime = (jumpForce + Mathf.Sqrt(Mathf.Max(0f, jumpForce * jumpForce - 2f * gravity * verticalChange))) / gravity;
        var reachWithMargin = Mathf.Max(1.5f, scrollSpeed * landingTime * 0.72f - 2.4f);
        var spawnWindow = Mathf.Max(1.5f, spawnAhead + playerHalfWidth - width * 0.5f - 2f);
        var maxEdgeGap = Mathf.Min(14f, reachWithMargin, spawnWindow);
        var edgeGap = Mathf.Lerp(1.5f, maxEdgeGap, difficulty) * Random.Range(0.94f, 1.06f);
        edgeGap = Mathf.Clamp(edgeGap, 1.5f, maxEdgeGap);

        return new PlatformGenerationPlan
        {
            Width = width,
            Height = nextY,
            CenterDistance = previousWidth * 0.5f + width * 0.5f + edgeGap,
            Difficulty = difficulty,
            Tier = nextTier,
        };
    }

    private int FindNearestTier(float y)
    {
        var nearest = 0;
        var nearestDistance = Mathf.Abs(y - _lanes[0]);
        for (var i = 1; i < _lanes.Length; i++)
        {
            var distance = Mathf.Abs(y - _lanes[i]);
            if (distance < nearestDistance)
            {
                nearest = i;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private int ChooseTier(List<int> candidates, int currentTier, float difficulty)
    {
        if (candidates.Count == 0)
        {
            return currentTier;
        }

        var totalWeight = 0f;
        foreach (var tier in candidates)
        {
            totalWeight += GetTierWeight(tier, currentTier, difficulty);
        }

        var roll = Random.Range(0f, totalWeight);
        foreach (var tier in candidates)
        {
            roll -= GetTierWeight(tier, currentTier, difficulty);
            if (roll <= 0f)
            {
                return tier;
            }
        }

        return candidates[candidates.Count - 1];
    }

    private float GetTierWeight(int tier, int currentTier, float difficulty)
    {
        if (tier == currentTier)
        {
            return _flatRun >= 2 ? 0.15f : 1.4f - difficulty;
        }

        return 0.35f + difficulty;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using LiveWall.Core.Models;

namespace LiveWall.Core.Playback
{
    public static class PlaylistRotation
    {
        public static WallpaperItem ChooseNext(
            IReadOnlyList<WallpaperItem> items,
            string currentId,
            RotationOrder order,
            Random random)
        {
            if (items == null || items.Count == 0) return null;
            if (items.Count == 1) return items[0];

            if (order == RotationOrder.Random)
            {
                List<WallpaperItem> candidates = items
                    .Where(item => !string.Equals(item.Id, currentId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (candidates.Count == 0) candidates = items.ToList();
                var rng = random ?? new Random();
                return candidates[rng.Next(candidates.Count)];
            }

            int index = -1;
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, currentId, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }
            return index < 0 ? items[0] : items[(index + 1) % items.Count];
        }
    }
}

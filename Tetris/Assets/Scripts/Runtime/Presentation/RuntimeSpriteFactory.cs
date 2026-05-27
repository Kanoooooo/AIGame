using System.Collections.Generic;
using UnityEngine;

namespace AIGame.Tetris
{
    public static class RuntimeSpriteFactory
    {
        private static Sprite whiteSprite;
        private static Sprite circleSprite;
        private static readonly Dictionary<string, Sprite> PatternSprites = new Dictionary<string, Sprite>();

        public static Sprite GetWhiteSprite()
        {
            if (whiteSprite != null)
            {
                return whiteSprite;
            }

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "RuntimeWhiteTexture"
            };

            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            whiteSprite.name = "RuntimeWhiteSprite";
            return whiteSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (circleSprite != null)
            {
                return circleSprite;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "RuntimeCircleTexture"
            };

            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var radius = size * 0.46f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var alpha = distance <= radius ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            circleSprite.name = "RuntimeCircleSprite";
            return circleSprite;
        }

        public static Sprite GetPatternSprite(IReadOnlyList<string> patternRows)
        {
            var cacheKey = string.Join("|", patternRows);
            if (PatternSprites.TryGetValue(cacheKey, out var cachedSprite))
            {
                return cachedSprite;
            }

            const int textureSize = 128;
            const int cellSize = 26;
            const int cellGap = 4;
            const int bevelSize = 3;
            var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = $"RuntimePattern_{cacheKey}"
            };

            for (var y = 0; y < textureSize; y++)
            {
                for (var x = 0; x < textureSize; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            var maxColumns = 0;
            for (var rowIndex = 0; rowIndex < patternRows.Count; rowIndex++)
            {
                maxColumns = Mathf.Max(maxColumns, patternRows[rowIndex].Length);
            }

            var patternPixelWidth = maxColumns * cellSize + Mathf.Max(0, maxColumns - 1) * cellGap;
            var patternPixelHeight = patternRows.Count * cellSize + Mathf.Max(0, patternRows.Count - 1) * cellGap;
            var startX = (textureSize - patternPixelWidth) / 2;
            var startY = (textureSize - patternPixelHeight) / 2;

            for (var row = 0; row < patternRows.Count; row++)
            {
                var pattern = patternRows[row];
                for (var column = 0; column < pattern.Length; column++)
                {
                    if (pattern[column] != '#')
                    {
                        continue;
                    }

                    var originX = startX + column * (cellSize + cellGap);
                    var originY = textureSize - startY - ((row + 1) * cellSize + row * cellGap);
                    for (var localY = 0; localY < cellSize; localY++)
                    {
                        for (var localX = 0; localX < cellSize; localX++)
                        {
                            if (localX < bevelSize && localY < bevelSize - localX)
                            {
                                continue;
                            }

                            if (localX >= cellSize - bevelSize && localY < localX - (cellSize - bevelSize) + 1)
                            {
                                continue;
                            }

                            if (localX < bevelSize && localY >= cellSize - (bevelSize - localX))
                            {
                                continue;
                            }

                            if (localX >= cellSize - bevelSize && localY >= cellSize - (localX - (cellSize - bevelSize) + 2))
                            {
                                continue;
                            }

                            var pixelX = originX + localX;
                            var pixelY = originY + localY;
                            texture.SetPixel(pixelX, pixelY, Color.white);
                        }
                    }
                }
            }

            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), textureSize);
            sprite.name = $"RuntimePatternSprite_{cacheKey}";
            PatternSprites[cacheKey] = sprite;
            return sprite;
        }
    }
}

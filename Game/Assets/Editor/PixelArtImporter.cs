using System.IO;
using UnityEditor;
using UnityEngine;

namespace Raft.EditorTools
{
    // GDD 11: mọi hình trong Assets/Art dùng PPU 32 (1 ô 32px = 1 unit), Point, không nén.
    // Điểm neo: hình vuông -> giữa hình. Hình cao hơn rộng (công trình 32x48 có phần nhô lên trên ô)
    // -> giữa phần vuông dưới cùng, để phần ô vẫn nằm đúng giữa ô và phần thừa nhô lên trên.
    public class PixelArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() { return 3; }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            int w, h;
            if (ReadPngSize(assetPath, out w, out h) && h > w)
            {
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = new Vector2(0.5f, (w * 0.5f) / h);
            }
            else st.spriteAlignment = (int)SpriteAlignment.Center;
            st.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(st);
        }

        // Kích thước ảnh PNG đọc từ khối IHDR ở đầu file (trước khi Unity nhập ảnh).
        static bool ReadPngSize(string path, out int w, out int h)
        {
            w = h = 0;
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var b = new byte[24];
                    if (f.Read(b, 0, 24) < 24 || b[1] != 'P' || b[2] != 'N' || b[3] != 'G') return false;
                    w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                    h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                    return true;
                }
            }
            catch (IOException) { return false; }
        }
    }
}

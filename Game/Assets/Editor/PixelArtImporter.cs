using System.IO;
using UnityEditor;
using UnityEngine;

namespace Raft.EditorTools
{
    // GDD 11: mọi hình trong Assets/Art dùng PPU 32 (1 ô 32px = 1 unit), Point, không nén.
    // Điểm neo ở đáy (vị trí của vật = chỗ chạm sàn), cho khớp World.Ground (đường sàn hàng 24 của ô):
    //   Units/      người khung 16: neo ở chân (mép dưới hàng 13 -> cách đáy hình 2px)
    //   Buildings/  công trình, cây, đá: neo ở đường sàn (mép dưới hàng 24 của ô -> cách đáy hình 7px)
    //   còn lại     (ô nền, đồ vật, icon, dấu hiệu): giữa hình
    public class PixelArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() { return 4; }

        const float FeetFromBottom = 2f, GroundFromBottom = 7f;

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
            bool sized = ReadPngSize(assetPath, out w, out h);
            if (sized && assetPath.StartsWith("Assets/Art/Units/"))
            {
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = new Vector2(0.5f, FeetFromBottom / h);
            }
            else if (sized && assetPath.StartsWith("Assets/Art/Buildings/"))
            {
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = new Vector2(0.5f, GroundFromBottom / h);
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

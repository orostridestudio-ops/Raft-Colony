using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Raft
{
    // WASD / phím mũi tên / giữ chuột giữa để kéo; lăn chuột để phóng to (theo mức pixel chuẩn).
    public class CameraController : MonoBehaviour
    {
        public float panSpeed = 10f;
        [Tooltip("Các mức độ phân giải gốc (rộng); cao = rộng * 9/16")]
        public int[] zoomWidths = { 240, 320, 400, 480 };
        public int zoomIndex = 3;

        PixelPerfectCamera ppc;
        Camera cam;
        Vector3 dragMouse, dragCam;

        void Start()
        {
            ppc = GetComponent<PixelPerfectCamera>();
            cam = GetComponent<Camera>();
            ApplyZoom();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var move = new Vector3(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"), 0);
            transform.position += move * panSpeed * dt * (zoomWidths[zoomIndex] / 480f);

            // Kéo bằng chuột giữa: tính theo khoảng chuột đã di trên màn hình kể từ lúc bấm (không dùng điểm thế giới
            // dưới chuột, vì Pixel Perfect Camera làm tròn vị trí camera mỗi khung hình -> điểm đó lệch qua lại, camera giật).
            if (Input.GetMouseButtonDown(2))
            {
                dragMouse = Input.mousePosition;
                dragCam = transform.position;
            }
            if (Input.GetMouseButton(2))
            {
                float unitsPerPixel = 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight);
                var d = (Input.mousePosition - dragMouse) * unitsPerPixel;
                transform.position = new Vector3(dragCam.x - d.x, dragCam.y - d.y, dragCam.z);
            }

            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0 && zoomIndex > 0) { zoomIndex--; ApplyZoom(); }
            if (wheel < 0 && zoomIndex < zoomWidths.Length - 1) { zoomIndex++; ApplyZoom(); }
            Clamp();
        }

        // Đưa camera tới một điểm (bấm lần 2 vào ảnh thuyền viên).
        public void FocusOn(Vector3 p)
        {
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            Clamp();
        }

        // Giữ khung nhìn trong vùng nước đã vẽ (World.waterArea) để không kéo ra ngoài bản đồ.
        // Mép trái chừa thêm vì lưới nước dời theo dòng tới 3 ô.
        void Clamp()
        {
            var W = World.I;
            if (W == null || cam == null) return;
            var a = W.waterArea;
            float minX = a.xMin - 0.5f + 3f, maxX = a.xMax - 0.5f;
            float minY = a.yMin - 0.5f, maxY = a.yMax - 0.5f;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            var p = transform.position;
            p.x = maxX - minX > 2 * halfW ? Mathf.Clamp(p.x, minX + halfW, maxX - halfW) : (minX + maxX) * 0.5f;
            p.y = maxY - minY > 2 * halfH ? Mathf.Clamp(p.y, minY + halfH, maxY - halfH) : (minY + maxY) * 0.5f;
            transform.position = p;
        }

        void ApplyZoom()
        {
            if (ppc == null) return;
            ppc.refResolutionX = zoomWidths[zoomIndex];
            ppc.refResolutionY = zoomWidths[zoomIndex] * 9 / 16;
        }
    }
}

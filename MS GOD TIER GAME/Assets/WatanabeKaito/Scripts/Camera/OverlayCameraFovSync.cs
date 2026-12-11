using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// URP の Overlay カメラ（UICamera 等）の FOV・レンズ設定を
/// ベースカメラ（Main Camera）へ毎フレームおよび描画直前に同期するコンポーネント。
/// ステルスズームイン等で Main Camera の FOV が変化した際に、
/// WorldSpace UI（ターゲット照準・びっくりマーク等）が画面中央方向へズレる現象を防ぐ。
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(Camera))]
public class OverlayCameraFovSync : MonoBehaviour
{
    [Header("同期元のベースカメラ（未設定時は親または Camera.main を自動取得）")]
    [SerializeField] private Camera m_sourceCamera;

    [Header("物理カメラ設定（FocalLength / SensorSize / LensShift 等）も同期するか")]
    [SerializeField] private bool m_syncPhysicalPropertiesFlag = true;

    private Camera m_overlayCamera; // 同期先の Overlay カメラ

    private void Awake()
    {
        ResolveCameras();
    }

    private void OnEnable()
    {
        ResolveCameras();
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        SyncCameraLens();
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
    }

    private void LateUpdate()
    {
        SyncCameraLens();
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera == null)
        {
            return;
        }

        if (m_overlayCamera == null || m_sourceCamera == null)
        {
            ResolveCameras();
        }

        // Base カメラのスタック描画開始前、または Overlay カメラ自身の描画直前に必ず最新値へ同期する
        if (renderingCamera == m_overlayCamera || renderingCamera == m_sourceCamera)
        {
            SyncCameraLens();
        }
    }

    private void ResolveCameras()
    {
        if (m_overlayCamera == null)
        {
            m_overlayCamera = GetComponent<Camera>();
        }

        if (m_sourceCamera == null && transform.parent != null)
        {
            Camera parentCamera = transform.parent.GetComponentInParent<Camera>();
            if (parentCamera != null && parentCamera != m_overlayCamera)
            {
                m_sourceCamera = parentCamera;
            }
        }

        if (m_sourceCamera == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera != m_overlayCamera)
            {
                m_sourceCamera = mainCamera;
            }
        }
    }

    private void SyncCameraLens()
    {
        if (m_overlayCamera == null || m_sourceCamera == null)
        {
            ResolveCameras();
            if (m_overlayCamera == null || m_sourceCamera == null)
            {
                return;
            }
        }

        m_overlayCamera.orthographic = m_sourceCamera.orthographic;
        if (m_sourceCamera.orthographic)
        {
            m_overlayCamera.orthographicSize = m_sourceCamera.orthographicSize;
        }
        else
        {
            m_overlayCamera.fieldOfView = m_sourceCamera.fieldOfView;
        }

        if (m_syncPhysicalPropertiesFlag)
        {
            m_overlayCamera.usePhysicalProperties = m_sourceCamera.usePhysicalProperties;
            if (m_sourceCamera.usePhysicalProperties)
            {
                m_overlayCamera.focalLength = m_sourceCamera.focalLength;
                m_overlayCamera.sensorSize = m_sourceCamera.sensorSize;
                m_overlayCamera.lensShift = m_sourceCamera.lensShift;
                m_overlayCamera.gateFit = m_sourceCamera.gateFit;
            }
        }
    }
}

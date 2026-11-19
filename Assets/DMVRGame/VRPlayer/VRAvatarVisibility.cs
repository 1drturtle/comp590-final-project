using UnityEngine;

[DefaultExecutionOrder(11000)]
public class VRAvatarVisibility : MonoBehaviour
{
    [SerializeField]
    private VRAvatarDriver _driver;

    [SerializeField]
    private Renderer[] _headRenderers;

    [SerializeField]
    private Camera[] _vrCameras;

    [SerializeField]
    private Camera[] _observerCameras;

    [Tooltip(
        "Only renderers owned by the SDK hand/controller visuals, never interaction/provider objects."
    )]
    [SerializeField]
    private Renderer[] _metaVisuals;
    private bool[] _originalRenderingOff;
    private int[] _originalVRMasks,
        _originalObserverMasks;
    private int[] _originalHeadLayers;
    private int _headLayer;
    private bool _ready;

    private void Awake()
    {
        _headLayer = LayerMask.NameToLayer("VRAvatarHead");
        _originalHeadLayers = new int[_headRenderers.Length];
        for (int i = 0; i < _headRenderers.Length; i++)
            if (_headRenderers[i] != null)
                _originalHeadLayers[i] = _headRenderers[i].gameObject.layer;
        _originalRenderingOff = new bool[_metaVisuals.Length];
        for (int i = 0; i < _metaVisuals.Length; i++)
            if (_metaVisuals[i] != null)
                _originalRenderingOff[i] = _metaVisuals[i].forceRenderingOff;
        _originalVRMasks = new int[_vrCameras.Length];
        _originalObserverMasks = new int[_observerCameras.Length];
        for (int i = 0; i < _vrCameras.Length; i++)
            if (_vrCameras[i] != null)
                _originalVRMasks[i] = _vrCameras[i].cullingMask;
        for (int i = 0; i < _observerCameras.Length; i++)
            if (_observerCameras[i] != null)
                _originalObserverMasks[i] = _observerCameras[i].cullingMask;
        _ready = true;
        ConfigureCameras();
    }

    private void OnEnable()
    {
        if (_ready)
            ConfigureCameras();
    }

    private void ConfigureCameras()
    {
        if (_headLayer < 0)
            return;
        for (int i = 0; i < _headRenderers.Length; i++)
            if (_headRenderers[i] != null)
                _headRenderers[i].gameObject.layer = _headLayer;
        int bit = 1 << _headLayer;
        for (int i = 0; i < _vrCameras.Length; i++)
            if (_vrCameras[i] != null)
                _vrCameras[i].cullingMask &= ~bit;
        for (int i = 0; i < _observerCameras.Length; i++)
            if (_observerCameras[i] != null)
                _observerCameras[i].cullingMask |= bit;
    }

    private void LateUpdate()
    {
        bool suppress = _driver != null && _driver.isActiveAndEnabled && _driver.HandsTracked;
        for (int i = 0; i < _metaVisuals.Length; i++)
            if (_metaVisuals[i] != null)
                _metaVisuals[i].forceRenderingOff = suppress || _originalRenderingOff[i];
    }

    private void OnDisable()
    {
        if (!_ready)
            return;
        for (int i = 0; i < _headRenderers.Length; i++)
            if (_headRenderers[i] != null)
                _headRenderers[i].gameObject.layer = _originalHeadLayers[i];
        for (int i = 0; i < _metaVisuals.Length; i++)
            if (_metaVisuals[i] != null)
                _metaVisuals[i].forceRenderingOff = _originalRenderingOff[i];
        for (int i = 0; i < _vrCameras.Length; i++)
            if (_vrCameras[i] != null)
                _vrCameras[i].cullingMask = _originalVRMasks[i];
        for (int i = 0; i < _observerCameras.Length; i++)
            if (_observerCameras[i] != null)
                _observerCameras[i].cullingMask = _originalObserverMasks[i];
    }
}

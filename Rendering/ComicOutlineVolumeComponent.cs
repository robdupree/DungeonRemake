using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[System.Serializable, VolumeComponentMenu("Custom/Comic Outline")]
public class ComicOutlineVolumeComponent : VolumeComponent, IPostProcessComponent
{
    [Header("Outline Settings")]
    public ClampedFloatParameter outlineThickness = new ClampedFloatParameter(1.0f, 0.1f, 5.0f);
    public ColorParameter outlineColor = new ColorParameter(Color.black);

    [Header("Edge Detection")]
    public ClampedFloatParameter depthSensitivity = new ClampedFloatParameter(1.0f, 0.1f, 10.0f);
    public ClampedFloatParameter normalSensitivity = new ClampedFloatParameter(1.0f, 0.1f, 10.0f);
    public ClampedFloatParameter luminanceSensitivity = new ClampedFloatParameter(1.0f, 0.1f, 10.0f);

    [Header("Brightness Fade")]
    public ClampedFloatParameter brightnessFadeStart = new ClampedFloatParameter(0.3f, 0.0f, 1.0f);
    public ClampedFloatParameter brightnessFadeEnd = new ClampedFloatParameter(0.8f, 0.0f, 1.0f);

    [Header("Curvature")]
    public ClampedFloatParameter curvatureSensitivity = new ClampedFloatParameter(1.0f, 0.1f, 10.0f);
    public BoolParameter enableCurvature = new BoolParameter(true);

    [Header("Blending")]
    public ComicOutlineBlendModeParameter blendMode = new ComicOutlineBlendModeParameter(ComicOutlineBlendMode.Multiply);

    [Header("Debug")]
    public BoolParameter debugMode = new BoolParameter(false);

    public bool IsActive() => outlineThickness.value > 0.1f;

    public bool IsTileCompatible() => false;
}

public enum ComicOutlineBlendMode
{
    Multiply = 0,
    Lerp = 1,
    PureMultiply = 2,
    Overlay = 3
}

[System.Serializable]
public class ComicOutlineBlendModeParameter : VolumeParameter<ComicOutlineBlendMode>
{
    public ComicOutlineBlendModeParameter(ComicOutlineBlendMode value, bool overrideState = false)
        : base(value, overrideState) { }
}
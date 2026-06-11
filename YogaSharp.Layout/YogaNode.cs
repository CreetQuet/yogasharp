using System.Runtime.InteropServices;
using YogaSharp.Core;
using YogaSharp.Core.Handles;
using YogaSharp.Core.Internal;

namespace YogaSharp.Layout;

public sealed class YogaNode : IDisposable {
    private readonly YogaNodeHandle _handle;
    private readonly List<YogaNode> _children;
    private YogaNative.YGMeasureFunc? _measureFuncDelegate;
    private MeasureFunction? _managedMeasureFunc;

    public delegate YogaMeasureResult MeasureFunction(YogaNode node, float width, YogaMeasureMode widthMode,
        float height, YogaMeasureMode heightMode);

    public YogaNode() {
        _handle = new YogaNodeHandle();
        _children = new List<YogaNode>();
    }

    public YogaNode(YogaConfig config) {
        _handle = new YogaNodeHandle(config.Handle.DangerousGetHandle());
        _children = new List<YogaNode>();
    }

    public void Dispose() {
        foreach (var child in _children) {
            child.Dispose();
        }

        _children.Clear();
        _handle.Dispose();
    }

    public void AddChild(YogaNode child, int index = -1) {
        int insertIndex = index >= 0 ? index : _children.Count;
        _children.Insert(insertIndex, child);
        YogaNative.YGNodeInsertChild(_handle.DangerousGetHandle(), child._handle.DangerousGetHandle(),
            (uint)insertIndex);
    }

    public void RemoveChild(YogaNode child) {
        if (_children.Remove(child)) {
            YogaNative.YGNodeRemoveChild(_handle.DangerousGetHandle(), child._handle.DangerousGetHandle());
        }
    }

    public void ClearChildren() {
        _children.Clear();
        YogaNative.YGNodeRemoveAllChildren(_handle.DangerousGetHandle());
    }

    public void CalculateLayout(float availableWidth = float.NaN, float availableHeight = float.NaN) {
        YogaNative.YGNodeCalculateLayout(_handle.DangerousGetHandle(), availableWidth, availableHeight,
            YGDirection.LTR);
    }

    public YogaLayout Layout => new YogaLayout(
        YogaNative.YGNodeLayoutGetLeft(_handle.DangerousGetHandle()),
        YogaNative.YGNodeLayoutGetTop(_handle.DangerousGetHandle()),
        YogaNative.YGNodeLayoutGetWidth(_handle.DangerousGetHandle()),
        YogaNative.YGNodeLayoutGetHeight(_handle.DangerousGetHandle())
    );

    /// <summary>
    /// True when a measure function has been attached to this node. Yoga only permits
    /// dirtying nodes that own a measure function.
    /// </summary>
    public bool HasMeasureFunction => _managedMeasureFunc != null;

    /// <summary>
    /// Whether Yoga currently considers this node dirty (i.e. it will be re-laid-out and,
    /// for measure nodes, re-measured on the next CalculateLayout).
    /// </summary>
    public bool IsDirty => YogaNative.YGNodeIsDirty(_handle.DangerousGetHandle());

    /// <summary>
    /// Mark this node dirty so Yoga re-invokes its measure function on the next layout
    /// pass, discarding the cached measurement. Required after the measured content
    /// changes (e.g. a label's text or font size) without any Yoga style property
    /// changing — otherwise Yoga reuses the stale cached size. No-op on nodes without a
    /// measure function, since Yoga forbids (and asserts on) dirtying those directly.
    /// </summary>
    public void MarkDirty() {
        if (_managedMeasureFunc == null) return;
        YogaNative.YGNodeMarkDirty(_handle.DangerousGetHandle());
    }

    public void SetMeasureFunction(MeasureFunction measureFunc) {
        _managedMeasureFunc = measureFunc;
        _measureFuncDelegate = NativeMeasureFunc;
        YogaNative.YGNodeSetMeasureFunc(_handle.DangerousGetHandle(), _measureFuncDelegate);
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct MeasureResultPacker {
        [FieldOffset(0)] public float Width;
        [FieldOffset(4)] public float Height;
        [FieldOffset(0)] public ulong Result;
    }

    private ulong NativeMeasureFunc(IntPtr node, float width, int widthMode, float height, int heightMode) {
        if (_managedMeasureFunc == null) return 0;
        var result = _managedMeasureFunc(this, width, (YogaMeasureMode)widthMode, height, (YogaMeasureMode)heightMode);

        var packer = new MeasureResultPacker { Width = result.Width, Height = result.Height };
        return packer.Result;
    }

    public float Width {
        set => YogaNative.YGNodeStyleSetWidth(_handle.DangerousGetHandle(), value);
    }

    public float Height {
        set => YogaNative.YGNodeStyleSetHeight(_handle.DangerousGetHandle(), value);
    }

    public float MinWidth {
        set => YogaNative.YGNodeStyleSetMinWidth(_handle.DangerousGetHandle(), value);
    }

    public float MinHeight {
        set => YogaNative.YGNodeStyleSetMinHeight(_handle.DangerousGetHandle(), value);
    }

    public float MaxWidth {
        set => YogaNative.YGNodeStyleSetMaxWidth(_handle.DangerousGetHandle(), value);
    }

    public float MaxHeight {
        set => YogaNative.YGNodeStyleSetMaxHeight(_handle.DangerousGetHandle(), value);
    }

    public float Padding {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.All, value);
    }

    public float PaddingLeft
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Left, value);
    }

    public float PaddingTop
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Top, value);
    }

    public float PaddingRight
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Right, value);
    }

    public float PaddingBottom
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Bottom, value);
    }

    public float PaddingStart
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Start, value);
    }

    public float PaddingEnd
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.End, value);
    }

    public float PaddingHorizontal
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Horizontal, value);
    }

    public float PaddingVertical
    {
        set => YogaNative.YGNodeStyleSetPadding(_handle.DangerousGetHandle(), YGEdge.Vertical, value);
    }

    public float Margin {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.All, value);
    }

    public float MarginLeft
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Left, value);
    }

    public float MarginTop
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Top, value);
    }

    public float MarginRight
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Right, value);
    }

    public float MarginBottom
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Bottom, value);
    }

    public float MarginStart
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Start, value);
    }

    public float MarginEnd
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.End, value);
    }

    public float MarginHorizontal
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Horizontal, value);
    }

    public float MarginVertical
    {
        set => YogaNative.YGNodeStyleSetMargin(_handle.DangerousGetHandle(), YGEdge.Vertical, value);
    }

    public float Gap {
        set => YogaNative.YGNodeStyleSetGap(_handle.DangerousGetHandle(), YGGutter.All, value);
    }

    public float GapColumn
    {
        set => YogaNative.YGNodeStyleSetGap(_handle.DangerousGetHandle(), YGGutter.Column, value);
    }

    public float GapRow
    {
        set => YogaNative.YGNodeStyleSetGap(_handle.DangerousGetHandle(), YGGutter.Row, value);
    }

    public FlexDirection FlexDirection {
        set => YogaNative.YGNodeStyleSetFlexDirection(_handle.DangerousGetHandle(), (int)value);
    }

    public JustifyContent JustifyContent {
        set => YogaNative.YGNodeStyleSetJustifyContent(_handle.DangerousGetHandle(), (int)value);
    }

    public AlignItems AlignItems {
        set => YogaNative.YGNodeStyleSetAlignItems(_handle.DangerousGetHandle(), (int)value);
    }

    public AlignSelf AlignSelf {
        set => YogaNative.YGNodeStyleSetAlignSelf(_handle.DangerousGetHandle(), (int)value);
    }

    public PositionType PositionType {
        set => YogaNative.YGNodeStyleSetPositionType(_handle.DangerousGetHandle(), (int)value);
    }

    public float Position {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.All, value);
    }

    public float PositionLeft
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Left, value);
    }

    public float PositionTop
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Top, value);
    }

    public float PositionRight
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Right, value);
    }

    public float PositionBottom
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Bottom, value);
    }

    public float PositionStart
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Start, value);
    }

    public float PositionEnd
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.End, value);
    }

    public float PositionHorizontal
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Horizontal, value);
    }

    public float PositionVertical
    {
        set => YogaNative.YGNodeStyleSetPosition(_handle.DangerousGetHandle(), YGEdge.Vertical, value);
    }

    public Wrap Wrap {
        set => YogaNative.YGNodeStyleSetFlexWrap(_handle.DangerousGetHandle(), (int)value);
    }

    public Overflow Overflow {
        set => YogaNative.YGNodeStyleSetOverflow(_handle.DangerousGetHandle(), (int)value);
    }

    public Display Display {
        set => YogaNative.YGNodeStyleSetDisplay(_handle.DangerousGetHandle(), (int)value);
    }

    public float FlexGrow {
        set => YogaNative.YGNodeStyleSetFlexGrow(_handle.DangerousGetHandle(), value);
    }

    public float FlexShrink {
        set => YogaNative.YGNodeStyleSetFlexShrink(_handle.DangerousGetHandle(), value);
    }

    public float FlexBasis {
        set => YogaNative.YGNodeStyleSetFlexBasis(_handle.DangerousGetHandle(), value);
    }

    public float AspectRatio {
        set => YogaNative.YGNodeStyleSetAspectRatio(_handle.DangerousGetHandle(), value);
    }
}

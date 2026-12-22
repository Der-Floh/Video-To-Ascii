namespace VideoToAscii.Rendering;

internal sealed class FrameRendererCatalog(IEnumerable<IFrameRenderer> renderers)
{
    private readonly Dictionary<string, IFrameRenderer> _renderersByName =
        renderers.ToDictionary(renderer => renderer.Name, StringComparer.OrdinalIgnoreCase);

    public string[] Names => [.. _renderersByName.Keys];

    public IFrameRenderer Get(string name) => _renderersByName[name];
}

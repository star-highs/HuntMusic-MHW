using System;
using ImGuiNET;
using SharpPluginLoader.Core;

// OnUpdate is the only writer of the stage gate. Do not fetch the camera,
// player or a renderer object to decide whether it is safe to start rendering.
internal sealed class WorldStartup
{
    uint candidate;
    long since, next;
    volatile bool entered;
    internal bool Entered => entered;

    internal void Poll()
    {
        long now = Environment.TickCount64;
        if (entered || now < next) return;
        var area = Area.SingletonInstance;
        ObserveStage(area is null || area.Instance == 0 ? 0 : (uint)Area.CurrentStage, now);
    }

    internal void ObserveStage(uint stage, long now)
    {
        if (entered) return;
        // Match SPL's playable maps, including hubs, rooms and the training area.
        // Unknown, loading, character creation and debug stages stay local.
        bool playable = stage is >= 101 and < 200 or >= 201 and < 300 or
            >= 301 and < 400 or >= 401 and < 500 and not 407 and not 408 or >= 501 and < 600;
        if (!playable || stage != candidate || now < since || now > next + 350)
        {
            candidate = playable ? stage : 0;
            since = now;
        }
        next = now + 100;
        if (playable && now - since >= 1000) entered = true;
    }

    // Only the render callback touches these. SPL can reinitialize its DX11
    // backend twice at the same resolution without changing the ImGui context.
    internal enum State { Waiting, Reset, Ready }
    nint context, backend, fontTexture;
    long first, previous;
    int frames;
    bool drawing;

    internal unsafe State CheckRenderer()
    {
        nint ctx = ImGui.GetCurrentContext();
        long now = Environment.TickCount64;
        if (ctx == 0) return ObserveRenderer(0, 0, 0, now);
        var io = ImGui.GetIO();
        var atlas = io.Fonts;
        return ObserveRenderer(ctx, io.BackendRendererUserData, atlas.NativePtr == null ? 0 : atlas.TexID, now);
    }

    internal State ObserveRenderer(nint ctx, nint renderer, nint font, long now)
    {
        bool valid = ctx != 0 && renderer != 0 && font != 0;
        bool changed = ctx != context || renderer != backend || font != fontTexture;
        if (!valid || changed || (!drawing && now - previous > 250))
        {
            bool reset = drawing;
            context = ctx;
            backend = renderer;
            fontTexture = font;
            first = previous = now;
            frames = valid ? 1 : 0;
            drawing = false;
            return reset ? State.Reset : State.Waiting;
        }
        previous = now;
        if (!drawing && ++frames >= 4 && now - first >= 200) drawing = true;
        return drawing ? State.Ready : State.Waiting;
    }
}

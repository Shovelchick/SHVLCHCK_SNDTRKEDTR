// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using Microsoft.Xna.Framework.Graphics;
using Xna = Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor.Ui;

/// <summary>Draws the triangles of the draw lists with MonoGame.</summary>
internal sealed class GuiRenderer
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly RasterizerState _scissor = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private Texture2D _texture;
    private int _generation = -1;
    private DrawVertex[] _vertices = new DrawVertex[4096];
    private int[] _indices = new int[16384];

    /// <param name="device">The graphics card.</param>
    public GuiRenderer(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { TextureEnabled = true, VertexColorEnabled = true };
        _texture = new Texture2D(device, FontAtlas.Size, FontAtlas.Size);
    }

    /// <summary>Draws the lists, in order, one on top of the next.</summary>
    /// <param name="atlas">The glyphs.</param>
    /// <param name="lists">What to draw.</param>
    /// <param name="width">The back buffer's width in pixels.</param>
    /// <param name="height">The back buffer's height in pixels.</param>
    /// <param name="scale">Pixels per layout unit.</param>
    public void Render(FontAtlas atlas, IReadOnlyList<DrawList> lists, int width, int height, float scale)
    {
        Upload(atlas);

        // All the lists go into one buffer, so that the card is asked to draw once for each clip rectangle.
        int vertices = 0, indices = 0;
        foreach (var list in lists)
        {
            vertices += list.VertexCount;
            indices += list.IndexCount;
        }

        if (indices == 0) return;
        if (_vertices.Length < vertices) _vertices = new DrawVertex[vertices * 2];
        if (_indices.Length < indices) _indices = new int[indices * 2];
        List<DrawCommand> commands = [];
        int vertexAt = 0, indexAt = 0;
        foreach (var list in lists)
        {
            Array.Copy(list.Vertices, 0, _vertices, vertexAt, list.VertexCount);
            for (var i = 0; i < list.IndexCount; i++) _indices[indexAt + i] = list.Indices[i] + vertexAt;
            foreach (var command in list.Commands)
                if (command.IndexCount > 0) commands.Add(command with { FirstIndex = command.FirstIndex + indexAt });
            vertexAt += list.VertexCount;
            indexAt += list.IndexCount;
        }

        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = _scissor;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _effect.Projection = Xna.Matrix.CreateOrthographicOffCenter(0, width / scale, height / scale, 0, -1, 1);
        _effect.Texture = _texture;
        var screen = new Xna.Rectangle(0, 0, width, height);
        foreach (var command in commands)
        {
            var left = (int)MathF.Floor(command.Clip.X * scale);
            var top = (int)MathF.Floor(command.Clip.Y * scale);
            var right = (int)MathF.Ceiling(command.Clip.Z * scale);
            var bottom = (int)MathF.Ceiling(command.Clip.W * scale);
            var clip = Xna.Rectangle.Intersect(new Xna.Rectangle(left, top, right - left, bottom - top), screen);
            if (clip.Width <= 0 || clip.Height <= 0) continue;
            _device.ScissorRectangle = clip;
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _vertices, 0, vertexAt, _indices,
                    command.FirstIndex, command.IndexCount / 3);
            }
        }
    }

    // Copies the rows of the atlas that changed. After the atlas has been emptied the whole picture goes.
    private void Upload(FontAtlas atlas)
    {
        var (first, last) = atlas.TakeChanges();
        if (_generation != atlas.Generation)
        {
            (first, last) = (0, FontAtlas.Size);
            _generation = atlas.Generation;
        }

        if (last <= first) return;
        var rows = last - first;
        var data = new byte[rows * FontAtlas.Size * 4];
        Array.Copy(atlas.Pixels, first * FontAtlas.Size * 4, data, 0, data.Length);
        _texture.SetData(0, new Xna.Rectangle(0, first, FontAtlas.Size, rows), data, 0, data.Length);
    }
}

// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0


using System.Runtime.InteropServices;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Graphics;
using Xna = Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>Draws Dear ImGui output with MonoGame, including ImGui 1.92's dynamic textures.</summary>
internal sealed unsafe class ImGuiRenderer(GraphicsDevice device)
{
    private static readonly VertexDeclaration Vertex = new(
        20,
        new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
        new VertexElement(8, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 0));

    private readonly BasicEffect _effect = new(device) { TextureEnabled = true, VertexColorEnabled = true };
    private readonly RasterizerState _scissor = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private readonly Dictionary<ulong, Texture2D> _textures = [];
    private ulong _nextId = 1;
    private byte[] _vertices = [];
    private short[] _indices = [];

    /// <param name="data">What to draw.</param>
    /// <param name="width">Back buffer width in pixels.</param>
    /// <param name="height">Back buffer height in pixels.</param>
    /// <param name="scale">Pixels per unit of the draw data.</param>
    public void Render(ImDrawDataPtr data, int width, int height, float scale)
    {
        var textures = data.Textures;
        for (var i = 0; i < textures.Size; i++) Update(textures[i]);

        device.BlendState = BlendState.NonPremultiplied;
        device.DepthStencilState = DepthStencilState.None;
        device.RasterizerState = _scissor;
        device.SamplerStates[0] = SamplerState.LinearClamp;
        _effect.Projection = Xna.Matrix.CreateOrthographicOffCenter(0, width / scale, height / scale, 0, -1, 1);

        for (var n = 0; n < data.CmdListsCount; n++)
        {
            var list = data.CmdLists[n];
            var vertexBytes = list.VtxBuffer.Size * sizeof(ImDrawVert);
            if (_vertices.Length < vertexBytes) _vertices = new byte[vertexBytes * 2];
            if (_indices.Length < list.IdxBuffer.Size) _indices = new short[list.IdxBuffer.Size * 2];
            Marshal.Copy((nint)list.VtxBuffer.Data, _vertices, 0, vertexBytes);
            Marshal.Copy((nint)list.IdxBuffer.Data, _indices, 0, list.IdxBuffer.Size);

            for (var c = 0; c < list.CmdBuffer.Size; c++)
            {
                var cmd = list.CmdBuffer[c];
                var area = cmd.ClipRect * scale;
                var clip = new Xna.Rectangle((int)area.X, (int)area.Y,
                    (int)(area.Z - area.X), (int)(area.W - area.Y));
                clip = Xna.Rectangle.Intersect(clip, new Xna.Rectangle(0, 0, width, height));
                if (clip.Width <= 0 || clip.Height <= 0 || cmd.ElemCount == 0) continue;
                device.ScissorRectangle = clip;
                _effect.Texture = _textures[(ulong)cmd.GetTexID().Handle];
                foreach (var pass in _effect.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    var count = list.VtxBuffer.Size - (int)cmd.VtxOffset;
                    device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList,
                        _vertices, (int)cmd.VtxOffset, count, _indices, (int)cmd.IdxOffset, (int)cmd.ElemCount / 3, Vertex);
                }
            }
        }
    }

    private void Update(ImTextureDataPtr texture)
    {
        switch (texture.Status)
        {
            case ImTextureStatus.WantCreate:
                var id = _nextId++;
                _textures[id] = new Texture2D(device, texture.Width, texture.Height);
                Upload(_textures[id], texture);
                texture.SetTexID(new ImTextureID(id));
                texture.SetStatus(ImTextureStatus.Ok);
                break;
            case ImTextureStatus.WantUpdates:
                Upload(_textures[(ulong)texture.TexID.Handle], texture);
                texture.SetStatus(ImTextureStatus.Ok);
                break;
            case ImTextureStatus.WantDestroy when texture.UnusedFrames > 0:
                if (_textures.Remove((ulong)texture.TexID.Handle, out var old)) old.Dispose();
                texture.SetTexID(default);
                texture.SetStatus(ImTextureStatus.Destroyed);
                break;
        }
    }

    private static void Upload(Texture2D target, ImTextureDataPtr source)
    {
        if (source.Format != ImTextureFormat.Rgba32) throw new NotSupportedException(source.Format.ToString());
        var bytes = new byte[source.Width * source.Height * 4];
        Marshal.Copy((nint)source.Pixels, bytes, 0, bytes.Length);
        target.SetData(bytes);
    }
}

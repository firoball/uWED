using UnityEngine;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Editing;
using uWED.Runtime.Registry;

/// <summary>
/// Look and settings shared by all map objects carrying its name: a region of an 8-bit image,
/// optionally followed by further animation frames to the right of it.
/// </summary>
public class SpriteType : NamedAsset, IBitmapRegion
{
    [SerializeField] string m_file = string.Empty;
    [SerializeField] int m_x;
    [SerializeField] int m_y;
    [SerializeField] int m_dx;
    [SerializeField] int m_dy;
    [SerializeField] int m_frames = 1;
    [SerializeField] float m_frameTime = 0.2f;
    [SerializeField] bool m_solid;
    [SerializeField] float m_frontAngle = 270f;

    [PropertyFile] public string File { get => m_file; set => m_file = value; }
    public int X { get => m_x; set => m_x = value; }
    public int Y { get => m_y; set => m_y = value; }
    public int Dx { get => m_dx; set => m_dx = value; }
    public int Dy { get => m_dy; set => m_dy = value; }
    public int Frames { get => m_frames; set => m_frames = Mathf.Max(1, value); }
    public float FrameTime { get => m_frameTime; set => m_frameTime = Mathf.Max(0f, value); }
    public bool Solid { get => m_solid; set => m_solid = value; }
    public float FrontAngle { get => m_frontAngle; set => m_frontAngle = Mathf.Repeat(value, 360f); }
}

/// <summary>The rectangle of one animation frame of a SpriteType.</summary>
public class SpriteFrame : IBitmapRegion
{
    readonly SpriteType m_type;
    readonly int m_index;

    public SpriteFrame(SpriteType type, int index)
    {
        m_type = type;
        m_index = index;
    }

    public string File => m_type.File;
    public int X => m_type.X + m_index * m_type.Dx;
    public int Y => m_type.Y;
    public int Dx => m_type.Dx;
    public int Dy => m_type.Dy;
}

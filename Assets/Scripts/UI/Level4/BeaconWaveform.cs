using UnityEngine;
using UnityEngine.UIElements;

/// <summary>UI Toolkit vector drawing; dashed player signal remains distinct without color.</summary>
public sealed class BeaconWaveform : VisualElement
{
    int frequency = 20;
    public BeaconWaveform()
    {
        style.flexGrow=1; pickingMode=PickingMode.Ignore;
        generateVisualContent += Draw;
    }
    public void SetFrequency(int value){frequency=value;MarkDirtyRepaint();}
    void Draw(MeshGenerationContext context)
    {
        if(contentRect.width<=0||contentRect.height<=0)return;
        var painter=context.painter2D;
        DrawWave(painter,0,new Color32(119,62,229,255),false);
        DrawWave(painter,(frequency-DistressBeaconPuzzle.TargetFrequency)*.08f,new Color32(0,142,112,255),true);
    }
    void DrawWave(Painter2D painter,float shift,Color color,bool dashed)
    {
        painter.strokeColor=color;painter.lineWidth=dashed?4:3;
        float width=contentRect.width-36,height=contentRect.height;
        for(int i=0;i<100;i++)
        {
            if(dashed && i%8>=5)continue;
            float x=18+width*i/100f,next=18+width*(i+1)/100f;
            painter.BeginPath();painter.MoveTo(new Vector2(x,height*.5f+Mathf.Sin(i*.12f+shift)*height*.3f));
            painter.LineTo(new Vector2(next,height*.5f+Mathf.Sin((i+1)*.12f+shift)*height*.3f));painter.Stroke();
        }
    }
}

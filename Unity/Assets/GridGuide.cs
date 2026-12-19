using UnityEngine;

// Project the exact footprint selected by the edit code. The guide never
// participates in raycasts, collision or persistent data.
public sealed class GridGuide
{
    Camera eye;

    void Line(Vector3 a,Vector3 b,float width=2)
    {
        Vector3 s=eye.WorldToScreenPoint(a),t=eye.WorldToScreenPoint(b);
        if(s.z<=.1f||t.z<=.1f)return;
        Vector2 start=new Vector2(s.x,Screen.height-s.y);
        Vector2 v=new Vector2(t.x-s.x,s.y-t.y);
        Matrix4x4 old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,start);
        GUI.DrawTexture(new Rect(start.x,start.y-width*.5f,v.magnitude+1,width),Texture2D.whiteTexture);
        GUI.matrix=old;
    }

    public void Draw(Camera camera,Vector3 center,float size,Color color)
    {
        if(Event.current.type!=EventType.Repaint)return;
        eye=camera;
        Color old=GUI.color;
        GUI.color=color;
        {
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                Line(center+new Vector3(-1,i,j)*(size*.5f),center+new Vector3(1,i,j)*(size*.5f));
                Line(center+new Vector3(i,-1,j)*(size*.5f),center+new Vector3(i,1,j)*(size*.5f));
                Line(center+new Vector3(i,j,-1)*(size*.5f),center+new Vector3(i,j,1)*(size*.5f));
            }
        }
        GUI.color=old;
    }
}

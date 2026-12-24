using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace XaiverDraw;

/// <summary>Six original geometric line icons; no font-icon glyphs, textures or external assets.</summary>
internal static class WorkspaceCardIcons
{
    public static void Draw(ImDrawListPtr dl,int destination,Vector2 center,float size,uint ink)
    {
        Vector2 P(float x,float y)=>center+new Vector2(x-.5f,y-.5f)*size;
        float stroke=Math.Max(1.6f,size*.055f);
        void Line(float x1,float y1,float x2,float y2)=>dl.AddLine(P(x1,y1),P(x2,y2),ink,stroke);
        void Box(float x1,float y1,float x2,float y2)=>dl.AddRect(P(x1,y1),P(x2,y2),ink,size*.055f,ImDrawFlags.RoundCornersAll,stroke);
        void Circle(float x,float y,float r)=>dl.AddCircle(P(x,y),size*r,ink,24,stroke);
        switch(destination)
        {
            case 1: // linked modules
                Box(.12f,.12f,.42f,.42f);Box(.58f,.12f,.88f,.42f);
                Box(.12f,.58f,.42f,.88f);Box(.58f,.58f,.88f,.88f);
                Line(.42f,.27f,.58f,.27f);Line(.27f,.42f,.27f,.58f);Line(.73f,.42f,.73f,.58f);Line(.42f,.73f,.58f,.73f);
                break;
            case 2: // pencil + geometry
                Circle(.40f,.58f,.30f);
                Line(.42f,.56f,.82f,.16f);Line(.82f,.16f,.94f,.28f);Line(.94f,.28f,.54f,.68f);Line(.54f,.68f,.36f,.74f);Line(.36f,.74f,.42f,.56f);Line(.73f,.25f,.85f,.37f);
                break;
            case 3: // fight event list
                Box(.2f,.09f,.8f,.91f);
                for(int row=0;row<3;row++){float y=.29f+row*.21f;Circle(.34f,y,.035f);Line(.47f,y,.69f,y);}
                break;
            case 4: // compass/live map
                Circle(.5f,.5f,.37f);Line(.5f,.06f,.5f,.17f);Line(.5f,.83f,.5f,.94f);Line(.06f,.5f,.17f,.5f);Line(.83f,.5f,.94f,.5f);
                dl.AddTriangle(P(.64f,.27f),P(.55f,.55f),P(.27f,.64f),ink,stroke);
                Line(.55f,.55f,.64f,.27f);Line(.55f,.55f,.27f,.64f);
                break;
            case 5: // database shelves
                Box(.15f,.10f,.85f,.35f);Box(.15f,.375f,.85f,.625f);Box(.15f,.65f,.85f,.90f);
                for(int row=0;row<3;row++){float y=.225f+row*.275f;Line(.27f,y,.37f,y);Line(.59f,y,.73f,y);}
                break;
            case 6: // settings controls
                for(int row=0;row<3;row++){float y=.23f+row*.27f,x=row==1?.33f:.67f;Line(.12f,y,x-.13f,y);Line(x+.13f,y,.88f,y);Circle(x,y,.12f);}
                break;
        }
    }
}

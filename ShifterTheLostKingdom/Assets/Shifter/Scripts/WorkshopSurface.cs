using System;
using UnityEngine;

namespace ShifterGame
{
    // Planar UVs on the hand-built architecture use metres. Each plate has its own repeat size.
    public static class WorkshopSurface
    {
        public static void Apply(Material material)
        {
            var name = material.name;
            string plate;
            float metres;
            Color modulation;
            if (Starts(name,"Paving") || Starts(name,"Edges") || Starts(name,"Capstones"))
            {
                plate="Quarry"; metres=4.1f;
                modulation=Starts(name,"Capstones")?Color.white:
                    name.Contains("blue")?new Color(.74f,.84f,.88f):name.Contains("ash")?
                    new Color(.89f,.79f,.73f):new Color(.94f,.9f,.85f);
            }
            else if(Starts(name,"Masonry") || Starts(name,"Silhouette"))
            {
                plate="Masonry"; metres=3.5f;
                modulation=Starts(name,"Silhouette")?new Color(.51f,.59f,.66f):new Color(.71f,.76f,.76f);
            }
            else if(Starts(name,"Brass") || Starts(name,"Copper") || Starts(name,"Iron"))
            {
                plate="FoundryMetal"; metres=1.95f;
                modulation=Starts(name,"Iron")?new Color(.69f,.78f,.85f):
                    Starts(name,"Copper")?new Color(.69f,.95f,.82f):new Color(1f,.9f,.64f);
            }
            else if(name=="Water · deep jade")
            {
                plate="Canal"; metres=9.2f; modulation=Color.white;
                var water=Resources.Load<Shader>("Shifter/Print/CanalFlow");
                if(water) material.shader=water;
            }
            else return;
            material.SetTexture("_BaseMap",Resources.Load<Texture2D>("Shifter/Print/"+plate));
            material.SetTextureScale("_BaseMap",Vector2.one/metres);
            material.SetColor("_BaseColor",modulation);
        }
        static bool Starts(string name,string prefix) => name.StartsWith(prefix,StringComparison.Ordinal);
    }
}

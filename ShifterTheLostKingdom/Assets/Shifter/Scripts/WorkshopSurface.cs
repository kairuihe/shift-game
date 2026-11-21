using UnityEngine;

namespace ShifterGame
{
    public static class WorkshopSurface
    {
        public static void Apply(Material material)
        {
            if (material.name == "Window · sundown") return;
            var shader = material.name == "Water · deep jade"
                ? Resources.Load<Shader>("Shifter/Print/CanalFlow")
                : Shader.Find("Shifter/Etched Surface");
            if (shader) material.shader = shader;
        }
    }
}

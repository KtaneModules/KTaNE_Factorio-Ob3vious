
using System.Collections.Generic;

public class FactoryAssemblyStation : FactoryStation
{
    public AssemblyMaterial[] HeldItems { get; set; }

    private int _assemblyTimer = -1;

    public FactoryAssemblyModel Model { get; set; }

    public FactoryAssemblyStation(FactoryField field, int[] coordinate, bool horizontal) : base(field, new List<int[]> { coordinate, new int[] { coordinate[0] + (horizontal ? 1 : 0), coordinate[1] + (horizontal ? 0 : 1) } })
    {
        HeldItems = new AssemblyMaterial[3];
    }

    public void TryAssemble()
    {
        if (HeldItems[0] == null || HeldItems[1] == null)
            return;

        if (_assemblyTimer < 0)
            _assemblyTimer = 3;

        if (--_assemblyTimer < 0)
        {
            HeldItems[2] = Assemble(HeldItems[0], HeldItems[1]);
            HeldItems[0] = null; HeldItems[1] = null;

            if (Model != null)
            {
                Model.ConstructModel(HeldItems[2]);
            }

            return;
        }
    }

    private AssemblyMaterial Assemble(AssemblyMaterial part1, AssemblyMaterial part2)
    {
        //Prevent recursiveness
        if (part1 is AssemblyModuleMaterial && part2 is AssemblyModuleMaterial)
            return FactorioModule.Materials[0];

        if (part2 is AssemblyModuleMaterial)
        {
            AssemblyMaterial swap = part1;
            part1 = part2;
            part2 = swap;
        }
        if (part1 is AssemblyModuleMaterial)
        {
            //Prevent overloading
            if (((AssemblyModuleMaterial)part1).Parts.Count >= 3)
                return FactorioModule.Materials[0];

            return ((AssemblyModuleMaterial)part1).AddComponent(part2);
        }

        foreach (AssemblyRecipe recipe in FactorioModule.Recipes)
        {
            if (!recipe.CheckMatch(part1, part2))
                continue;

            return recipe.Result;
        }

        //Nothing worked
        return FactorioModule.Materials[0];
    }
}
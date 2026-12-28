
public class AssemblyRecipe
{
    public AssemblyMaterial Material1 { get; private set; }
    public AssemblyMaterial Material2 { get; private set; }

    public AssemblyMaterial Result { get; private set; }

    public AssemblyRecipe(AssemblyMaterial material1, AssemblyMaterial material2, AssemblyMaterial result)
    {
        Material1 = material1;
        Material2 = material2;
        Result = result;
    }

    public bool CheckMatch(AssemblyMaterial material1, AssemblyMaterial material2)
    {
        return (material1 == Material1 && material2 == Material2) || (material1 == Material2 && material2 == Material1);
    }
}
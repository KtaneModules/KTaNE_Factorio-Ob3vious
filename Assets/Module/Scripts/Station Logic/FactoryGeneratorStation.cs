public class FactoryGeneratorStation : FactoryBeltStation
{
    public AssemblyMaterial Material { get; private set; }

    public FactoryGeneratorStation(FactoryField field, int[] coordinate, int direction, AssemblyMaterial material) : base(field, coordinate, direction, false, false)
    {
        Material = material;
    }

    public void RefillGenerator()
    {
        HeldItem = Material;
        
        if (Model != null)
        {
            Model.ConstructModel(Material);
        }
    }

    public override void TryAccept()
    {

    }
}
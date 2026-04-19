namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Parameter
{
	public Type Type { get; set; }
	public string Name { get; set; }

	public Parameter(Type type, string Name)
	{
		Type = type;
		this.Name = Name;
	}

	public new Type GetType()
	{
		return Type;
	}

	public string GetName()
	{
		return Name;
	}
}

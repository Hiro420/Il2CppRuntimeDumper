namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Domain
{
	public IntPtr pointer;

	public static Domain GetCurrent()
	{
		var ptr = Il2CppApi.il2cpp_domain_get();
		if (ptr == IntPtr.Zero)
			throw new InvalidOperationException("Failed to get current Il2CppDomain.");
		return new Domain { pointer = ptr };
	}

	public List<Assembly> GetAssemblies()
	{
		var assemblies = new List<Assembly>();
		uint size = 0;
		nint* count = Il2CppApi.il2cpp_domain_get_assemblies(pointer, ref size);
		if (size <= 0)
			return assemblies;
		for (int i = 0; i < size; i++)
		{
			var assemblyPtr = count[i];
			if (assemblyPtr != 0)
				assemblies.Add(new Assembly { pointer = assemblyPtr });
		}
		return assemblies;
	}
}

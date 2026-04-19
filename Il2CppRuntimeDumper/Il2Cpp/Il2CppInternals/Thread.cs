namespace Il2CppRuntimeDumper.Il2Cpp;

internal class Thread
{
	public static void Attach(Domain domain)
	{
		if (domain == null)
			throw new ArgumentNullException(nameof(domain));
		Il2CppApi.il2cpp_thread_attach(domain.pointer);
	}
}

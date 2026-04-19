namespace Il2CppRuntimeDumper.Il2Cpp;

internal class Assembly
{
	public IntPtr pointer;

	public Image GetImage()
	{
		nint imagePtr = Il2CppApi.il2cpp_assembly_get_image(pointer);
		if (imagePtr == 0)
			throw new InvalidOperationException("Failed to get image from assembly.");
		return new Image { pointer = imagePtr };
	}
}

using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
// Exercise the built Cinema assembly against locally supplied game/mod assemblies.
// Reflection creates managed fixtures without constructing Unity engine objects.
if (args.Length != 2) throw new ArgumentException("Usage: LevelPaths <game directory> <Cinema DLL>");
var root = Path.GetFullPath(args[0]);
var paths = new[] { "Beat Saber_Data/Managed", "Plugins", "Libs", "IPA/Libs" }.Select(p => Path.Combine(root, p)).ToArray();
AssemblyLoadContext.Default.Resolving += (ctx, name) =>
{
	var file = paths.Select(p => Path.Combine(p, name.Name + ".dll")).FirstOrDefault(File.Exists);
	return file == null ? null : ctx.LoadFromAssemblyPath(file);
};
var cinema = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var models = Assembly.Load("DataModels");
var levelType = models.GetType("BeatmapLevel", true);
var level = RuntimeHelpers.GetUninitializedObject(levelType);
levelType.GetField("levelID").SetValue(level, "custom_level_CINEMA_REGRESSION");
levelType.GetField("songName").SetValue(level, " Cinema Test ");
var loaderType = cinema.GetType("BeatSaberCinema.VideoLoader", true);
var getPath = loaderType.GetMethod("GetLevelPath");
var getConfig = loaderType.GetMethod("GetConfigPath", new[] { levelType });
if (getPath.Invoke(null, new[] { level }) != null || getConfig.Invoke(null, new[] { level }) != null) throw new Exception("Missing custom song resolved to an unsafe path");
Console.WriteLine("PASS: missing custom song yields no video or config path");
levelType.GetField("hasPrecalculatedData").SetValue(level, true);
var expected = Path.Combine(Environment.CurrentDirectory, "Beat Saber_Data", "CustomLevels", "CinemaOSTVideos", "Cinema Test");
if ((string) getPath.Invoke(null, new[] { level }) != expected) throw new Exception("Official song path changed");
Console.WriteLine("PASS: official song retains trimmed OST folder");
var scLoader = Assembly.Load("SongCore").GetType("SongCore.Loader", true);

var customLoaderField = scLoader.GetField("<CustomLevelLoader>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
var customLoader = RuntimeHelpers.GetUninitializedObject(customLoaderField.FieldType);
// Simulate a live Unity object for the managed path resolver; no native methods are invoked.
var unityObject = Assembly.Load("UnityEngine.CoreModule").GetType("UnityEngine.Object", true);
unityObject.GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(customLoader, new IntPtr(1));
var savesField = customLoaderField.FieldType.GetField("_loadedBeatmapSaveData", BindingFlags.NonPublic | BindingFlags.Instance);
var saves = (System.Collections.IDictionary) Activator.CreateInstance(savesField.FieldType);
savesField.SetValue(customLoader, saves);
customLoaderField.SetValue(null, customLoader);
var saveType = savesField.FieldType.GetGenericArguments()[1];
var folderField = saveType.GetField("customLevelFolderInfo");

levelType.GetField("hasPrecalculatedData").SetValue(level, false);
foreach (var path in new[] { Path.Combine(Path.GetTempPath(), "Cinema regression", "CustomLevels", "Map"), Path.Combine(Path.GetTempPath(), "Cinema regression", "CustomWIPLevels", "Map"), Path.Combine(Path.GetTempPath(), "External song folder", "Map") })
{
	var save = RuntimeHelpers.GetUninitializedObject(saveType);
	var folder = RuntimeHelpers.GetUninitializedObject(folderField.FieldType);
	folderField.FieldType.GetField("folderPath").SetValue(folder, path);
	folderField.SetValue(save, folder);
	saves["custom_level_CINEMA_REGRESSION"] = save;
	if ((string) getPath.Invoke(null, new[] { level }) != path)
		throw new Exception("Custom folder changed: " + path);
	if ((string) getConfig.Invoke(null, new[] { level }) != Path.Combine(path, "cinema-video.json"))
		throw new Exception("Config not inside custom folder");
	Console.WriteLine("PASS: exact song/config folder: " + path);
}
saves.Clear();
if (getPath.Invoke(null, new[] { level }) != null || getConfig.Invoke(null, new[] { level }) != null) throw new Exception("Unloaded song resolved to an unsafe path");
Console.WriteLine("PASS: initialized loader with missing metadata yields no path");
var emptySave = RuntimeHelpers.GetUninitializedObject(saveType);
var emptyFolder = RuntimeHelpers.GetUninitializedObject(folderField.FieldType);
folderField.FieldType.GetField("folderPath").SetValue(emptyFolder, "");
folderField.SetValue(emptySave, emptyFolder);
saves["custom_level_CINEMA_REGRESSION"] = emptySave;
if (getPath.Invoke(null, new[] { level }) != null || getConfig.Invoke(null, new[] { level }) != null) throw new Exception("Empty folder resolved to a relative path");
Console.WriteLine("PASS: empty folder yields no path");
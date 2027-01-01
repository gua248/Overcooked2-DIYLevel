using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OC2DIYLevel.LevelSetBundles
{
    // The caller owns the bundle even if reading LevelSetInfo fails.
    public sealed class InfoBundle : IDisposable
    {
        public AssetBundle Bundle { get; private set; }
        public LevelSetInfoSO Info { get; private set; }
        public Exception Error { get; private set; }
        public AsyncOperation CurrentRequest { get; private set; }

        private static readonly Dictionary<string, AssetBundle> residentBundles =
            new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);

        private bool isResident;

        public IEnumerator Load(string path)
        {
            // Keep Unity's asynchronous requests alive until completion, including on disconnect.
            IEnumerator steps = Read(path);
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception ex) { Error = ex; break; }
                if (!more) break;
                CurrentRequest = steps.Current as AsyncOperation;
                yield return steps.Current;
            }
            CurrentRequest = null;
        }

        public static void LoadResident(string path)
        {
            path = Path.GetFullPath(path);
            if (!File.Exists(path) || residentBundles.ContainsKey(path))
                return;

            try
            {
                var bundle = AssetBundle.LoadFromFile(path);
                if (bundle != null)
                    residentBundles.Add(path, bundle);
                else
                    DIYLevelPlugin.Log("Unable to open " + path);
            }
            catch (Exception ex)
            {
                DIYLevelPlugin.Log(path + ": " + ex.Message);
            }
        }
        private IEnumerator Read(string path)
        {
            AssetBundle bundle;
            isResident = residentBundles.TryGetValue(Path.GetFullPath(path), out bundle);
            if (!isResident)
            {
                var open = AssetBundle.LoadFromFileAsync(path);
                yield return open;
                bundle = open.assetBundle;
            }

            Bundle = bundle;
            if (Bundle == null) throw new IOException("Unable to open " + path);
            var read = Bundle.LoadAssetAsync<LevelSetInfoSO>("LevelSetInfo");
            yield return read;
            Info = read.asset as LevelSetInfoSO;
            if (Info == null) throw new InvalidOperationException("Missing LevelSetInfo in " + path);
        }

        public void Dispose()
        {
            Info = null;
            if (!isResident && Bundle != null)
                Bundle.Unload(true);
            Bundle = null;
        }
    }

    public sealed class LevelSetCatalog
    {
        private readonly List<KeyValuePair<string, LevelSetMetadata>> entries =
            new List<KeyValuePair<string, LevelSetMetadata>>();
        private readonly List<int> pending = new List<int>();
        private bool generating;
        private int failed;
        private int unsaved;
        private readonly List<string> duplicates = new List<string>();
        private readonly List<string> duplicateBaseUIDs = new List<string>();

        public bool Ready { get; private set; }

        public List<KeyValuePair<string, LevelSetMetadata>> Entries { get { return entries; } }

        public void Scan(string root)
        {
            if (Directory.Exists(root))
            {
                foreach (string folder in Directory.GetDirectories(root))
                {
                    LevelSetMetadata data = null;
                    try { data = LevelSetMetadata.Read(folder); }
                    catch (Exception ex) { DIYLevelPlugin.Log(folder + ": " + ex.Message); }

                    // Reserve the original position even when only some sets need rebuilding.
                    if (data == null)
                    {
                        try
                        {
                            if (!FindInfo(folder).Any()) continue;
                        }
                        catch (Exception ex)
                        {
                            failed++;
                            DIYLevelPlugin.Log(folder + ": " + ex.Message);
                            continue;
                        }

                        pending.Add(entries.Count);
                    }

                    entries.Add(new KeyValuePair<string, LevelSetMetadata>(folder, data));
                }
            }

            if (pending.Count == 0) SetReady();
        }

        private void SetReady()
        {
            var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            entries.RemoveAll(pair =>
            {
                string uid = pair.Value.uid;
                if (string.IsNullOrEmpty(uid)) return false;

                string folder = Path.GetFileName(pair.Key);
                string first;

                if (!folders.TryGetValue(uid, out first))
                {
                    folders.Add(uid, folder);
                    return false;
                }

                duplicates.Add(first + " / " + folder);
                DIYLevelPlugin.Log($"Duplicate UID {uid}: kept {first}, skipped {folder}");

                return true;
            });

            foreach (var group in entries
                .Where(x => !string.IsNullOrEmpty(x.Value.baseUID))
                .GroupBy(x => x.Value.baseUID, StringComparer.OrdinalIgnoreCase))
            {
                if (group.Count() < 2) continue;

                string names = string.Join(" / ", group.Select(x => Path.GetFileName(x.Key)).ToArray());

                duplicateBaseUIDs.Add(names);
                DIYLevelPlugin.Log($"Duplicate baseUID {group.Key}: {names}");
            }

            Ready = true;
        }

        private static IEnumerable<FileInfo> FindInfo(string folder)
        {
            return new DirectoryInfo(folder).GetFiles("info*").Where(x => LevelSetMetadata.IsInfoFile(x.Name));
        }

        public IEnumerator Generate(CallbackVoid onComplete)
        {
            if (generating)
            {
                while (!Ready) yield return null;
                onComplete();
                yield break;
            }

            generating = true;
            T17DialogBox dialog = null;
            RectTransform messageRect = null;
            Vector2 originalPosition = Vector2.zero;
            try
            {
                dialog = T17DialogBoxManager.GetDialog(false);

                if (dialog != null)
                {
                    dialog.Initialize(UIUtils.GetLocalizedText("Preparing Custom Levels", "正在准备自制关卡"),
                        Progress(0), "", "", "", T17DialogBox.Symbols.Spinner, false, false, false);

                    if (dialog.m_Message != null)
                    {
                        messageRect = dialog.m_Message.rectTransform;
                        originalPosition = messageRect.anchoredPosition;
                        messageRect.anchoredPosition = originalPosition + Vector2.down * 60f;
                    }
                    dialog.Show();
                }

                for (int i = 0; i < pending.Count; ++i)
                {
                    if (dialog != null) dialog.SetMessage(Progress(i), false);
                    yield return null;
                    int index = pending[i];
                    string folder = entries[index].Key;
                    FileInfo file;
                    try { file = FindInfo(folder).Single(); }
                    catch (Exception ex)
                    {
                        failed++;
                        DIYLevelPlugin.Log("Expected one info bundle in " + folder + ": " + ex.Message);
                        continue;
                    }

                    using (var source = new InfoBundle())
                    {
                        yield return source.Load(file.FullName);
                        try
                        {
                            if (source.Error != null) throw source.Error;
                            var data = LevelSetMetadata.Create(source.Info, file);
                            entries[index] = new KeyValuePair<string, LevelSetMetadata>(folder, data);
                            if (!TryWrite(folder, data)) unsaved++;
                        }
                        catch (Exception ex)
                        {
                            failed++;
                            DIYLevelPlugin.Log(folder + ": " + ex);
                        }
                    }
                }
            }
            finally
            {
                entries.RemoveAll(x => x.Value == null);
                pending.Clear();
                SetReady();
                generating = false;
                if (messageRect != null)
                {
                    messageRect.anchoredPosition = originalPosition;
                }
                if (dialog != null) dialog.Hide();
            }

            onComplete();
            ShowWarnings();
        }

        private string Progress(int i)
        {
            string folder = Path.GetFileName(entries[pending[i]].Key);
            return UIUtils.GetLocalizedText(
                $"Generating level set metadata ({i + 1}/{pending.Count})\n{folder}\nProcessing new or updated level sets. Please wait...",
                $"正在生成关卡集元数据（{i + 1}/{pending.Count}）\n{folder}\n首次安装或更新后需要进行此操作，请稍候...");
        }

        public static bool TryWrite(string folder, LevelSetMetadata data)
        {
            try { data.Write(folder); return true; }
            catch (Exception ex)
            {
                DIYLevelPlugin.Log("Cannot write metadata in " + folder + ": " + ex.Message);
                return false;
            }
        }

        public void ShowWarnings()
        {
            var messages = new List<string>();

            if (failed + unsaved > 0)
                messages.Add(UIUtils.GetLocalizedText(
                    $"Custom levels: {failed} failed to load, {unsaved} failed to write metadata. See the log.",
                    $"自制关卡集有 {failed} 个加载失败，{unsaved} 个未能写入元数据。详情请查看日志。"));

            if (duplicates.Count > 0)
                messages.Add(UIUtils.GetLocalizedText(
                    "Duplicate level set UID (kept / skipped):",
                    "关卡集 UID 重复（保留 / 跳过）：") +
                    "\n" + string.Join("\n", duplicates.ToArray()));

            if (duplicateBaseUIDs.Count > 0)
                messages.Add(UIUtils.GetLocalizedText(
                    "Duplicate level set baseUID (all kept)",
                    "关卡集 baseUID 重复（均保留）") +
                    "\n" + string.Join("\n", duplicateBaseUIDs.ToArray()));

            if (messages.Count == 0) return;

            failed = unsaved = 0;
            duplicates.Clear();
            duplicateBaseUIDs.Clear();

            UIUtils.ShowWarningDialog(string.Join("\n\n", messages.ToArray()));
        }
    }
}

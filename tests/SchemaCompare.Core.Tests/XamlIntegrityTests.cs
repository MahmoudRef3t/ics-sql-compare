using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    /// <summary>
    /// WPF resolves styles, resource keys and event handlers at run time, so a wrong Style TargetType
    /// or a missing key builds clean and then crashes on the first launch. These checks read every
    /// XAML file and fail the build instead of the user.
    /// </summary>
    public class XamlIntegrityTests
    {
        private static readonly string[] HandlerAttributes =
        {
            "Click", "Loaded", "Checked", "Unchecked", "SelectionChanged", "PasswordChanged",
            "TextChanged", "MouseDoubleClick", "Closing", "Drop", "LostFocus", "GotFocus"
        };

        private static readonly HashSet<string> IgnoredKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            // WPF's own keys that may appear without being declared in our dictionaries.
            "AccentColor", "Theme"
        };

        [Fact]
        public void EveryStyleIsAppliedToTheTypeItTargets()
        {
            var problems = new List<string>();
            Dictionary<string, XElement> styles = CollectStyles(problems);
            Assert.True(styles.Count > 0, "no styles were found, the test is looking in the wrong place");

            foreach (string path in XamlFiles())
            {
                foreach (XElement element in Parse(path).Descendants())
                {
                    string styleKey = ResourceKey(element.Attribute("Style") == null ? null : element.Attribute("Style").Value);
                    if (styleKey == null)
                    {
                        continue;
                    }

                    XElement style;
                    if (!styles.TryGetValue(styleKey, out style))
                    {
                        continue; // reported by the resource-key test
                    }

                    string targetType = TargetTypeOf(style, styles);
                    if (string.IsNullOrEmpty(targetType))
                    {
                        continue; // a style with no TargetType applies to anything
                    }

                    string elementType = element.Name.LocalName;
                    if (!string.Equals(elementType, targetType, StringComparison.Ordinal))
                    {
                        problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                            + ": <" + elementType + " Style=\"{StaticResource " + styleKey + "}\"> but that style targets " + targetType);
                    }
                }
            }

            Assert.True(problems.Count == 0, "Style/TargetType mismatches (this is a run-time crash):\n" + string.Join("\n", problems));
        }

        [Fact]
        public void EveryResourceKeyThatIsUsedExists()
        {
            var problems = new List<string>();
            HashSet<string> defined = CollectDefinedKeys(problems);
            var reference = new Regex(@"\{(?:Static|Dynamic)Resource\s+([A-Za-z0-9_.\-]+)\s*\}", RegexOptions.Compiled);

            foreach (string path in XamlFiles())
            {
                XDocument document = Parse(path);
                foreach (XElement element in document.Descendants())
                {
                    foreach (XAttribute attribute in element.Attributes())
                    {
                        foreach (Match match in reference.Matches(attribute.Value))
                        {
                            string key = match.Groups[1].Value;
                            if (!defined.Contains(key) && !IgnoredKeys.Contains(key))
                            {
                                problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                                    + ": " + attribute.Name.LocalName + " uses " + key + ", which is not defined anywhere");
                            }
                        }
                    }
                }
            }

            Assert.True(problems.Count == 0, "Missing resource keys (run-time crash):\n" + string.Join("\n", problems));
        }

        [Fact]
        public void EveryEventHandlerInXamlExistsInTheCodeBehind()
        {
            var problems = new List<string>();
            foreach (string path in XamlFiles())
            {
                string codeBehind = path + ".cs";
                if (!File.Exists(codeBehind))
                {
                    continue;
                }

                string code = File.ReadAllText(codeBehind);
                foreach (XElement element in Parse(path).Descendants())
                {
                    foreach (string handlerName in HandlerAttributes)
                    {
                        XAttribute attribute = element.Attribute(handlerName);
                        if (attribute == null || attribute.Value.Contains("{"))
                        {
                            continue;
                        }

                        var method = new Regex(@"void\s+" + Regex.Escape(attribute.Value) + @"\s*\(", RegexOptions.Compiled);
                        if (!method.IsMatch(code))
                        {
                            problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                                + ": " + handlerName + "=\"" + attribute.Value + "\" has no method in "
                                + Path.GetFileName(codeBehind));
                        }
                    }
                }
            }

            Assert.True(problems.Count == 0, "Missing event handlers (run-time crash):\n" + string.Join("\n", problems));
        }

        [Fact]
        public void NoDuplicateNamesInOneFile()
        {
            var problems = new List<string>();
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            foreach (string path in XamlFiles())
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (XElement element in Parse(path).Descendants())
                {
                    XAttribute name = element.Attribute(x + "Name");
                    if (name == null || IsInsideTemplate(element))
                    {
                        // A ControlTemplate or DataTemplate starts its own name scope, so the same
                        // name inside two different templates is legal.
                        continue;
                    }

                    if (!names.Add(name.Value))
                    {
                        problems.Add(Path.GetFileName(path) + " line " + LineOf(element) + ": duplicate x:Name \"" + name.Value + "\"");
                    }
                }
            }

            Assert.True(problems.Count == 0, "Duplicate x:Name values:\n" + string.Join("\n", problems));
        }


        [Fact]
        public void EveryStaticResourceIsDefinedBeforeItIsUsed()
        {
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            var reference = new Regex(@"\{(?:Static|Dynamic)Resource\s+([A-Za-z0-9_.\-]+)\s*\}", RegexOptions.Compiled);
            var problems = new List<string>();

            List<string> files = XamlFiles().ToList();
            var documents = new Dictionary<string, XDocument>(StringComparer.Ordinal);
            var orderedKeys = new Dictionary<string, List<KeyDefinition>>(StringComparer.Ordinal);
            var orderOf = new Dictionary<string, Dictionary<XElement, int>>(StringComparer.Ordinal);

            foreach (string path in files)
            {
                XDocument document = Parse(path);
                documents[path] = document;
                var keys = new List<KeyDefinition>();
                var positions = new Dictionary<XElement, int>();
                int position = 0;
                foreach (XElement element in document.Descendants())
                {
                    positions[element] = position++;
                    XAttribute key = element.Attribute(x + "Key");
                    if (key != null)
                    {
                        keys.Add(new KeyDefinition(key.Value, positions[element], LineOf(element)));
                    }
                }

                orderedKeys[path] = keys;
                orderOf[path] = positions;
            }

            // Dictionaries merged into Application.Resources are loaded before any window body is
            // parsed, so their keys are visible everywhere in a window.
            var appMerged = new HashSet<string>(StringComparer.Ordinal);
            string appXaml = files.FirstOrDefault(path => Path.GetFileName(path) == "App.xaml");
            if (appXaml != null)
            {
                CollectMergedDictionaries(appXaml, files, appMerged);
            }

            // Everything else under Themes/ is a skin the WPF layer swaps in at run time, so it can
            // only ever be reached through DynamicResource.
            var themeFiles = files
                .Where(path => !appMerged.Contains(path)
                    && path.Contains(Path.DirectorySeparatorChar + "Themes" + Path.DirectorySeparatorChar))
                .ToList();

            // Application.Resources holds the merged dictionaries and its own keys, and it is built
            // before any window body is parsed, so a window may use any key from either.
            var appKeys = new HashSet<string>(
                appMerged.SelectMany(path => orderedKeys[path]).Select(key => key.Key), StringComparer.Ordinal);
            if (appXaml != null)
            {
                foreach (KeyDefinition own in orderedKeys[appXaml])
                {
                    appKeys.Add(own.Key);
                }
            }
            var themeKeys = new HashSet<string>(
                themeFiles.SelectMany(path => orderedKeys[path]).Select(key => key.Key), StringComparer.Ordinal);

            foreach (string path in files)
            {
                bool isDictionary = documents[path].Root != null && documents[path].Root.Name.LocalName == "ResourceDictionary";
                bool isApp = string.Equals(path, appXaml, StringComparison.Ordinal);
                List<KeyDefinition> keys = orderedKeys[path];

                foreach (XElement element in documents[path].Descendants())
                {
                    int position = orderOf[path][element];
                    foreach (XAttribute attribute in element.Attributes())
                    {
                        foreach (Match match in reference.Matches(attribute.Value))
                        {
                            string key = match.Groups[1].Value;
                            if (IgnoredKeys.Contains(key))
                            {
                                continue;
                            }

                            bool dynamic = match.Value.StartsWith("{DynamicResource", StringComparison.Ordinal);
                            if (dynamic)
                            {
                                if (keys.Any(k => k.Key == key) || appKeys.Contains(key) || themeKeys.Contains(key))
                                {
                                    continue;
                                }

                                problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                                    + ": {DynamicResource " + key + "} is not defined in any dictionary the app merges");
                                continue;
                            }

                            if (keys.Any(k => k.Key == key && k.Position < position))
                            {
                                continue;
                            }

                            // A dictionary merged into the app is fully loaded before a window body
                            // is parsed, so a window may use any of its keys.
                            if (!isDictionary && appKeys.Contains(key))
                            {
                                continue;
                            }

                            if (isApp && appKeys.Contains(key))
                            {
                                continue;
                            }

                            KeyDefinition later = keys.FirstOrDefault(k => k.Key == key);
                            if (later != null)
                            {
                                problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                                    + ": {StaticResource " + key + "} is used before it is defined (defined on line "
                                    + later.Line + "). A StaticResource only sees keys above it in the same dictionary,"
                                    + " so this throws XamlParseException on launch");
                            }
                            else
                            {
                                problems.Add(Path.GetFileName(path) + " line " + LineOf(element)
                                    + ": {StaticResource " + key + "} is not defined in " + Path.GetFileName(path)
                                    + " and not in any dictionary merged into Application.Resources");
                            }
                        }
                    }
                }
            }

            Assert.True(problems.Count == 0, "Resource keys that will throw at launch:\n" + string.Join("\n", problems));
        }

        [Fact]
        public void BothSkinsDefineTheSameKeys()
        {
            List<string> files = XamlFiles().ToList();
            var skins = files
                .Where(path => path.Contains(Path.DirectorySeparatorChar + "Themes" + Path.DirectorySeparatorChar))
                .Where(path => Path.GetFileName(path) == "Dark.xaml" || Path.GetFileName(path) == "Light.xaml")
                .ToList();

            Assert.Equal(2, skins.Count);

            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            var byFile = skins.ToDictionary(
                path => Path.GetFileName(path),
                path => new HashSet<string>(
                    Parse(path).Descendants()
                        .Select(element => element.Attribute(x + "Key"))
                        .Where(attribute => attribute != null)
                        .Select(attribute => attribute.Value),
                    StringComparer.Ordinal),
                StringComparer.Ordinal);

            var problems = new List<string>();
            foreach (string other in byFile.Keys)
            {
                foreach (string key in byFile[other].Except(byFile.Values.First(v => v != byFile[other])))
                {
                    problems.Add(key + " is only defined in " + other + ", so switching the skin loses it");
                }
            }

            Assert.True(problems.Count == 0, "Skin dictionaries disagree:\n" + string.Join("\n", problems));
        }

        private sealed class KeyDefinition
        {
            public KeyDefinition(string key, int position, string line)
            {
                Key = key;
                Position = position;
                Line = line;
            }

            public string Key { get; private set; }

            public int Position { get; private set; }

            public string Line { get; private set; }
        }

        private static void CollectMergedDictionaries(string path, List<string> files, HashSet<string> found)
        {
            string directory = Path.GetDirectoryName(path);
            foreach (XElement element in Parse(path).Descendants())
            {
                if (element.Name.LocalName != "ResourceDictionary")
                {
                    continue;
                }

                XAttribute source = element.Attribute("Source");
                if (source == null)
                {
                    continue;
                }

                string candidate = Path.GetFullPath(Path.Combine(directory, source.Value.Replace('/', Path.DirectorySeparatorChar)));
                if (!files.Contains(candidate) || !found.Add(candidate))
                {
                    continue;
                }

                CollectMergedDictionaries(candidate, files, found);
            }
        }

        // ------------------------------------------------------------- helpers

        private static Dictionary<string, XElement> CollectStyles(List<string> problems)
        {
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            var styles = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (string path in XamlFiles())
            {
                foreach (XElement element in Parse(path).Descendants())
                {
                    if (element.Name.LocalName != "Style")
                    {
                        continue;
                    }

                    XAttribute key = element.Attribute(x + "Key");
                    if (key == null)
                    {
                        continue;
                    }

                    if (styles.ContainsKey(key.Value))
                    {
                        problems.Add("style key \"" + key.Value + "\" is defined twice");
                        continue;
                    }

                    styles[key.Value] = element;
                }
            }

            return styles;
        }

        private static HashSet<string> CollectDefinedKeys(List<string> problems)
        {
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in XamlFiles())
            {
                foreach (XElement element in Parse(path).Descendants())
                {
                    XAttribute key = element.Attribute(x + "Key");
                    if (key != null)
                    {
                        keys.Add(key.Value);
                    }
                }
            }

            return keys;
        }

        private static string TargetTypeOf(XElement style, Dictionary<string, XElement> styles)
        {
            XAttribute targetType = style.Attribute("TargetType");
            if (targetType != null && !targetType.Value.Contains("{"))
            {
                // "local:MyControl" -> "MyControl"
                string value = targetType.Value.Trim();
                int colon = value.IndexOf(':');
                return colon >= 0 ? value.Substring(colon + 1) : value;
            }

            XAttribute basedOn = style.Attribute("BasedOn");
            string key = ResourceKey(basedOn == null ? null : basedOn.Value);
            if (key != null)
            {
                XElement parent;
                if (styles.TryGetValue(key, out parent))
                {
                    return TargetTypeOf(parent, styles);
                }
            }

            return null;
        }

        private static string ResourceKey(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            Match match = Regex.Match(value, @"\{(?:Static|Dynamic)Resource\s+([A-Za-z0-9_.\-]+)\s*\}");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static bool IsInsideTemplate(XElement element)
        {
            for (XElement parent = element.Parent; parent != null; parent = parent.Parent)
            {
                string name = parent.Name.LocalName;
                if (name == "ControlTemplate" || name == "DataTemplate" || name == "ItemsPanelTemplate"
                    || name == "HierarchicalDataTemplate" || name == "Style")
                {
                    return true;
                }
            }

            return false;
        }

        private static XDocument Parse(string path)
        {
            return XDocument.Load(path, LoadOptions.SetLineInfo);
        }

        private static string LineOf(XElement element)
        {
            return element is IXmlLineInfo info && info.HasLineInfo() ? info.LineNumber.ToString() : "?";
        }

        private static IEnumerable<string> XamlFiles()
        {
            string root = RepositoryRoot();
            return Directory.GetFiles(Path.Combine(root, "src"), "*.xaml", SearchOption.AllDirectories)
                .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                    && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
                .OrderBy(path => path);
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "SchemaCompare.sln")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("SchemaCompare.sln was not found above " + AppContext.BaseDirectory);
        }
    }
}

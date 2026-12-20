// A stand-in for the XML save tree of the game's Scribe: the saver, the loader and the extractor as the rules'
// ExposeData use them. ScribeTree.Save runs an ExposeData in Saving and gives the root it wrote under;
// ScribeTree.Load runs one in LoadingVars from a root. As in the game: a node is entered and left around what it
// holds, a value or a def is an element's text, a deep object is a node named by its class when it is not the
// declared type, a list is a node of "li" children, and a node nothing was written leaves the field as it is.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Xml;

namespace Verse
{
    public sealed class ScribeSaver
    {
        private readonly Stack<XmlElement> nodes = new();

        internal XmlDocument Document { get; } = new();

        internal XmlElement Current => nodes.Peek();

        internal void Start(XmlElement root)
        {
            nodes.Clear();
            nodes.Push(root);
        }

        public bool EnterNode(string label)
        {
            var element = Document.CreateElement(label);
            Current.AppendChild(element);
            nodes.Push(element);

            return true;
        }

        public void ExitNode()
        {
            if (nodes.Count > 1)
            {
                nodes.Pop();
            }
        }

        public void WriteAttribute(string name, string value) => Current.SetAttribute(name, value);

        public void WriteElement(string label, string value)
        {
            var element = Document.CreateElement(label);
            element.InnerText = value;
            Current.AppendChild(element);
        }
    }

    public sealed class ScribeLoader
    {
        private readonly Stack<XmlNode> parents = new();

        public XmlNode? curXmlParent;

        internal void Start(XmlNode root)
        {
            parents.Clear();
            curXmlParent = root;
        }

        public bool EnterNode(string nodeName)
        {
            if (curXmlParent?[nodeName] is not { } node)
            {
                return false;
            }

            parents.Push(curXmlParent);
            curXmlParent = node;

            return true;
        }

        // A node given, not looked up by name: the extractor reads one list item.
        public void EnterNode(XmlNode node)
        {
            parents.Push(curXmlParent!);
            curXmlParent = node;
        }

        public void ExitNode()
        {
            if (parents.Count > 0)
            {
                curXmlParent = parents.Pop();
            }
        }
    }

    public static class ScribeExtractor
    {
        public static T DefFromNode<T>(XmlNode subNode) where T : Def, new()
        {
            if (subNode == null || subNode.InnerText == null || subNode.InnerText == "null")
            {
                return null;
            }

            // The game's lookup is DefDatabase<T>.GetNamedSilentFail, which logs an error for a name nothing answers.
            return GenDefDatabase.GetDef(typeof(T), subNode.InnerText, false) as T;
        }

        public static T SaveableFromNode<T>(XmlNode subNode, object[] ctorArgs)
        {
            if (subNode == null)
            {
                return default(T)!;
            }

            // The saver's mark of null (IsNull="True", Scribe_Deep and Scribe_Collections): nothing is read, as the game's
            // extractor does — the field takes null, and a list or a dictionary keeps the null among its values.
            if (subNode.Attributes?["IsNull"]?.Value.ToLower() == "true")
            {
                return default(T)!;
            }

            try
            {
                Scribe.loader.EnterNode(subNode);
                var classAttribute = subNode.Attributes?["Class"];
                var type = classAttribute == null ? typeof(T) : GenTypes.GetTypeInAnyAssembly(classAttribute.Value, null);

                if (type == null)
                {
                    Scribe.loader.ExitNode();
                    Log.Error("Could not find type named '" + classAttribute?.Value + "' in any assembly. XML: " + subNode.OuterXml);

                    return default(T)!;
                }

                var value = (T)(ctorArgs.Length != 0 ? Activator.CreateInstance(type, ctorArgs) : Activator.CreateInstance(type));
                ((IExposable)value).ExposeData();
                Scribe.loader.ExitNode();

                return value;
            }
            catch (Exception ex)
            {
                // As the game does in its finally: the node is left even when the object did not read, so that what
                // comes after it in the parent reads on.
                Scribe.loader.ExitNode();
                Log.Error("Exception loading object from XML: " + ex.Message + " XML: " + subNode.OuterXml);

                return default(T)!;
            }
        }

        public static T SaveableFromXml<T>(XmlNode node, params object[] ctorArgs) => SaveableFromNode<T>(node, ctorArgs);
    }

    public static class GenTypes
    {
        public static Type? GetTypeInAnyAssembly(string typeName, string? namespaceIfAmbiguous = null)
        {
            var type = Type.GetType(typeName, false);

            if (type != null)
            {
                return type;
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetType(typeName, false) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        public static string GetTypeNameWithoutIgnoredNamespaces(Type type) => type.FullName!;
    }

    public static class ParseHelper
    {
        public static object FromString(string str, Type type)
        {
            var actual = Nullable.GetUnderlyingType(type) ?? type;

            return actual.IsEnum ? Enum.Parse(actual, str) : Convert.ChangeType(str, actual, CultureInfo.InvariantCulture);
        }
    }

    public static class ScribeTree
    {
        // The root the expose wrote its tree under.
        public static XmlElement Save(Action expose)
        {
            // A new saver each time: it owns the document the tree grows in.
            Scribe.saver = new ScribeSaver();
            var document = Scribe.saver.Document;
            var root = document.CreateElement("save");
            document.AppendChild(root);
            Scribe.saver.Start(root);
            Scribe.mode = LoadSaveMode.Saving;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }

            return root;
        }

        public static void Load(XmlElement root, Action expose)
        {
            Scribe.loader.Start(root);
            Scribe.mode = LoadSaveMode.LoadingVars;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }
        }

        // The phase after the loading one, as the game runs it: what a rule drops or mends on load happens here.
        public static void PostLoadInit(Action expose)
        {
            Scribe.mode = LoadSaveMode.PostLoadInit;

            try
            {
                expose();
            }
            finally
            {
                Scribe.mode = LoadSaveMode.Inactive;
            }
        }
    }
}

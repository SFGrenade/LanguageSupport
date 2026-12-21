using System.IO;
using System.Text;
using System.Xml;

namespace LanguageSupport;

internal static class LanguageNameCompatibility
{
    // Unity 6 reads LANG_CURRENT; older packs only needed LANG_<code>.
    // Return an in-memory alias without changing the user's language file.
    internal static string WithCurrentName(string contents, string languageCode)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        try
        {
            using var text = new StringReader(contents);
            using var reader = XmlReader.Create(text, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });
            document.Load(reader);
        }
        catch (XmlException)
        {
            // Leave invalid input to the game's normal parser/error handling.
            return contents;
        }

        var root = document.DocumentElement;
        if (root == null || root.Name != "entries") return contents;

        XmlElement legacyName = null;
        foreach (XmlNode node in root.ChildNodes)
        {
            if (node is not XmlElement entry || entry.Name != "entry") continue;
            string name = entry.GetAttribute("name");
            if (name == "LANG_CURRENT") return contents;
            if (name == "LANG_" + languageCode) legacyName = entry;
        }
        if (legacyName == null) return contents;

        var currentName = (XmlElement)legacyName.CloneNode(true);
        currentName.SetAttribute("name", "LANG_CURRENT");
        // Separate entries so ReadToFollowing does not skip the newly added one
        // after ReadElementContentAsString advances the game's XML reader.
        root.AppendChild(document.CreateWhitespace("\n"));
        root.AppendChild(currentName);
        root.AppendChild(document.CreateWhitespace("\n"));

        var result = new StringBuilder();
        using (var writer = XmlWriter.Create(result, new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            // Keep character-reference CRs intact when the game parses the result.
            NewLineHandling = NewLineHandling.Entitize
        }))
        {
            document.WriteTo(writer);
        }
        return result.ToString();
    }
}

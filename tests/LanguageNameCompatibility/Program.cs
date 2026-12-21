using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using LanguageSupport;

int checks = 0;

void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
}

Dictionary<string, string> ReadEntriesLikeGame(string contents)
{
    var entries = new Dictionary<string, string>();
    using var text = new StringReader(contents);
    using var reader = XmlReader.Create(text);
    // Match the game's XML traversal, including its advancement between entries.
    while (reader.ReadToFollowing("entry"))
    {
        reader.MoveToFirstAttribute();
        string key = reader.Value;
        reader.MoveToElement();
        entries[key] = reader.ReadElementContentAsString().Trim();
    }
    return entries;
}

void AddsLegacyNameWithoutChangingOtherEntries()
{
    const string oldPack = "<entries>\n"
        + "<entry name=\"LANG_NL\">Taal &amp; æøå</entry>\n"
        + "<entry name=\"OTHER\">{0}&lt;br&gt;Text</entry>\n"
        + "</entries>";

    string migrated = LanguageNameCompatibility.WithCurrentName(oldPack, "NL");
    var entries = ReadEntriesLikeGame(migrated);
    Check(entries["LANG_CURRENT"] == "Taal & æøå", "Legacy name alias is readable by the game");
    Check(entries["LANG_NL"] == "Taal & æøå", "Legacy key retained");
    Check(entries["OTHER"] == "{0}<br>Text", "Other values preserved");
    Check(entries.Count == 3, "Exactly one entry added");
    Check(migrated.Contains("\n<entry name=\"LANG_CURRENT\">Taal &amp; æøå</entry>\n"),
        "Alias separated from adjacent entries");
    Check(LanguageNameCompatibility.WithCurrentName(migrated, "NL") == migrated,
        "Repeated loading is unchanged");
    Check(LanguageNameCompatibility.WithCurrentName(oldPack, "FR") == oldPack,
        "No fallback to a different language");
}

void PreservesExplicitCurrentName()
{
    foreach (string value in new[] { "Current", "" })
    {
        string current = "<entries>\n"
            + "<entry name=\"LANG_CURRENT\">" + value + "</entry>\n"
            + "<entry name=\"LANG_NL\">Legacy</entry>\n"
            + "</entries>";
        Check(LanguageNameCompatibility.WithCurrentName(current, "NL") == current,
            "Explicit current name retained, including an empty name");
    }
}

void PreservesCharacterReferencesWhenReparsed()
{
    var values = new Dictionary<string, string>
    {
        ["decimal carriage return"] = "one&#13;two",
        ["hexadecimal carriage return"] = "one&#xD;two",
        ["line feed"] = "one&#xA;two",
        ["CRLF references"] = "one&#13;&#10;two",
        ["literal CRLF"] = "one\r\ntwo",
        ["CDATA"] = "<![CDATA[A & B]]>",
        ["escaped markup"] = "{0}&lt;br&gt;Text",
        ["empty entry"] = ""
    };
    foreach (var value in values)
    {
        string original = "<entries>\n"
            + "<entry name=\"LANG_NL\">Taal</entry>\n"
            + "<entry name=\"OTHER\">" + value.Value + "</entry>\n"
            + "</entries>";
        string migrated = LanguageNameCompatibility.WithCurrentName(original, "NL");
        var before = ReadEntriesLikeGame(original);
        var after = ReadEntriesLikeGame(migrated);
        Check(after["OTHER"] == before["OTHER"], "Preserved " + value.Key);
        Check(after["LANG_CURRENT"] == before["LANG_NL"], "Alias present with " + value.Key);
    }

    const string nameWithCr = "<entries>\n<entry name=\"LANG_NL\">one&#13;two</entry>\n</entries>";
    var names = ReadEntriesLikeGame(LanguageNameCompatibility.WithCurrentName(nameWithCr, "NL"));
    Check(names["LANG_CURRENT"] == "one\rtwo", "Character reference preserved in alias itself");
}

void LeavesUnsupportedInputUnchanged()
{
    var inputs = new Dictionary<string, string>
    {
        ["empty input"] = "",
        ["invalid XML"] = "<broken",
        ["different root"] = "<other><entry name=\"LANG_NL\">Name</entry></other>",
        ["prohibited DTD"] = "<!DOCTYPE entries [<!ENTITY name SYSTEM 'file:///not-read'>]>"
            + "<entries><entry name=\"LANG_NL\">&name;</entry></entries>"
    };
    foreach (var input in inputs)
    {
        Check(LanguageNameCompatibility.WithCurrentName(input.Value, "NL") == input.Value,
            "Unchanged " + input.Key);
    }
}

AddsLegacyNameWithoutChangingOtherEntries();
PreservesExplicitCurrentName();
PreservesCharacterReferencesWhenReparsed();
LeavesUnsupportedInputUnchanged();
Console.WriteLine($"PASS: {checks} compatibility checks");

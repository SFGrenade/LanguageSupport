using System;
using System.Xml;
using LanguageSupport;

int checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
}
var oldPack = "<entries>\n<entry name=\"LANG_NL\">Taal &amp; æøå</entry>\n<entry name=\"OTHER\">{0}&lt;br&gt;Text</entry>\n</entries>";
var migrated = LanguageNameCompatibility.WithCurrentName(oldPack, "NL");
var xml = new XmlDocument(); xml.LoadXml(migrated);
Check(xml.SelectSingleNode("/entries/entry[@name='LANG_CURRENT']").InnerText == "Taal & æøå", "Legacy name alias");
Check(xml.SelectSingleNode("/entries/entry[@name='LANG_NL']").InnerText == "Taal & æøå", "Legacy key retained");
Check(xml.SelectSingleNode("/entries/entry[@name='OTHER']").InnerText == "{0}<br>Text", "Other values preserved");
Check(xml.SelectNodes("/entries/entry").Count == 3, "Only one new entry");
Check(migrated.Contains("\n<entry name=\"LANG_CURRENT\">Taal &amp; æøå</entry>\n"), "Alias occupies its own line");
Check(LanguageNameCompatibility.WithCurrentName(migrated, "NL") == migrated, "Idempotent");
Check(LanguageNameCompatibility.WithCurrentName(oldPack, "FR") == oldPack, "No cross-language fallback");
foreach (var value in new[] { "Current", "" })
{
    var current = "<entries><entry name=\"LANG_CURRENT\">" + value + "</entry><entry name=\"LANG_NL\">Legacy</entry></entries>";
    Check(LanguageNameCompatibility.WithCurrentName(current, "NL") == current, "Explicit current name retained");
}
foreach (var input in new[] { "", "<broken", "<other><entry name=\"LANG_NL\">Name</entry></other>", "<!DOCTYPE entries [<!ENTITY name SYSTEM 'file:///not-read'>]><entries><entry name=\"LANG_NL\">&name;</entry></entries>" })
    Check(LanguageNameCompatibility.WithCurrentName(input, "NL") == input, "Invalid or unsupported XML unchanged");
Console.WriteLine($"PASS: {checks} compatibility checks");

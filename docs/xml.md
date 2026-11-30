# System.Text.Xml

XML for the programs: a reader that pulls the nodes one after the other, a writer that checks what it writes, a document in memory (the DOM)
and XPath 1.0. The names and the members are those of .NET (`System.Xml`), in the namespace `System.Text.Xml`.

```
using System.Text.Xml;

XmlDocument doc = new XmlDocument();
doc.LoadXml("<lib><book id='1'><title>A</title></book></lib>");
foreach (XmlNode book in doc.SelectNodes("//book[@id > 0]"))
    Console.WriteLine(book["title"].InnerText);
```

## The reader: `XmlReader`

`XmlReader.Create(TextReader | Stream | path [, XmlReaderSettings])`. The text is read when the reader is made; the bytes of a stream or a file
are decoded by the byte order mark, else by the `encoding` of the declaration, else as UTF-8.

* Nodes: `Read()`, `NodeType`, `Name`, `LocalName`, `Prefix`, `NamespaceURI`, `Value`, `Depth`, `IsEmptyElement`, `LineNumber`, `LinePosition`.
  An empty element `<a/>` has no end element. Attributes: `AttributeCount`, `GetAttribute`, `this[..]`, `MoveToAttribute`,
  `MoveToFirstAttribute`, `MoveToNextAttribute`, `MoveToElement`, `ReadAttributeValue`. The declarations of the namespaces are attributes
  (their namespace is `http://www.w3.org/2000/xmlns/`).
* The helpers: `MoveToContent`, `IsStartElement`, `ReadStartElement`, `ReadEndElement`, `ReadElementContentAsString/Int/Long/Double/Boolean/
  Decimal/DateTime`, `ReadContentAsString`, `ReadToFollowing`, `ReadToDescendant`, `ReadToNextSibling`, `Skip`, `ReadInnerXml`, `ReadOuterXml`.
* The text is checked: the end tags, one root element, the duplicate attributes, the prefixes, the characters, the references. The error is an
  `XmlException` with `LineNumber` and `LinePosition`, and the reader is in the state `Error`.
* `XmlReaderSettings`: `IgnoreWhitespace`, `IgnoreComments`, `IgnoreProcessingInstructions`, `DtdProcessing`, `CloseInput`,
  `MaxCharactersFromEntities` (10 million), `MaxCharactersInDocument`.
* A document type declaration is an error (`DtdProcessing.Prohibit`, the default). With `Ignore` it is read (a node of the type
  `DocumentType`) and its entities are not known; with `Parse` the entities `<!ENTITY name "text">` of the internal subset are used in the
  content and in the attributes. An entity that has markup is not supported, and the characters that the entities make are counted.
  There are no external entities, no validation, no default attributes.

## The writer: `XmlWriter`

`XmlWriter.Create(TextWriter | StringBuilder | Stream | path [, XmlWriterSettings])`. `WriteStartDocument`, `WriteStartElement(prefix, name, ns)`,
`WriteAttributeString`, `WriteElementString`, `WriteString`, `WriteCData`, `WriteComment`, `WriteProcessingInstruction`, `WriteRaw`,
`WriteDocType`, `WriteValue(..)`, `WriteNode(reader, defattr)`, `WriteAttributes(reader, defattr)`, `WriteEndElement` (`<a />`),
`WriteFullEndElement` (`<a></a>`), `WriteEndDocument`, `Flush`, `Close` (the elements that are open are closed).

* The namespaces are declared when they are used: the start tag is kept until its content or its end, so that the declaration is made in it,
  once; an attribute in a namespace gets a prefix (`p1`, `p2` ...) when it has none. `LookupPrefix(ns)` tells the prefix that is in scope.
* What is not valid is an `ArgumentException` (a name, a `--` in a comment, a character that XML does not have, a lone surrogate), an
  `InvalidOperationException` (the order of the calls: a second root, an attribute after the content, text outside of the root) or an `XmlException`
  (an attribute that is there twice).
* `XmlWriterSettings`: `Indent`, `IndentChars` (two spaces), `NewLineChars` (`\n`), `NewLineOnAttributes`, `OmitXmlDeclaration`, `Encoding`,
  `CloseOutput`, `CheckCharacters`. An element that has text is not indented, nor are the elements inside of it. The declaration of a writer of a
  `StringWriter` says `utf-16` (as in .NET), the one of a stream or a file says the encoding of the settings.
* `XmlWriter.Flush` does not write the start tag that is still open (the tag is written when it is known).

## The document: `XmlDocument`

`Load(path | Stream | TextReader | XmlReader)`, `LoadXml(text)`, `Save(path | Stream | TextWriter | XmlWriter)`, `OuterXml`, `InnerXml`, `InnerText`.
The nodes are made by the document (`CreateElement`, `CreateAttribute`, `CreateTextNode`, `CreateCDataSection`, `CreateComment`,
`CreateProcessingInstruction`, `CreateXmlDeclaration`, `CreateDocumentType`, `CreateDocumentFragment`, `CreateWhitespace`) and put in a tree:
`AppendChild`, `PrependChild`, `InsertBefore`, `InsertAfter`, `RemoveChild`, `ReplaceChild`, `RemoveAll`, `CloneNode`, `ImportNode`, `Normalize`.
A node that is inserted is removed from where it was; a fragment is inserted as its children. A node of another document, an ancestor, a node of a type
that the parent cannot have (a text in the document, a second root, a declaration that is not first) are errors.

* The types: `XmlElement`, `XmlAttribute` (its value is a string, it has no children), `XmlText`, `XmlCDataSection`, `XmlComment`, `XmlWhitespace`,
  `XmlSignificantWhitespace`, `XmlProcessingInstruction`, `XmlDeclaration`, `XmlDocumentType`, `XmlDocumentFragment`; `XmlNodeList` (`ChildNodes` is
  live; the lists that a search gives are of the nodes that were found), `XmlAttributeCollection`.
* The white space between the elements is not loaded (`PreserveWhitespace`), but the one of `xml:space="preserve"` is. A loaded `<a></a>` has
  `IsEmpty == false` and is saved as it was; a loaded `<a/>` is saved as `<a />`.
* The entities of the document type are expanded when the document is loaded (there are no nodes of references).
* The namespaces: `GetNamespaceOfPrefix`, `GetPrefixOfNamespace`; the declarations are attributes of the elements, and the writer declares what is
  missing. `XmlNamespaceManager` (`AddNamespace`, `LookupNamespace`, `PushScope` ...) gives the prefixes of the paths.
* `GetElementsByTagName(name | local, ns)`; `this[name]` of a node is its first child element of the name.

## XPath 1.0

`SelectNodes(path [, XmlNamespaceManager])`, `SelectSingleNode`, `Evaluate` (a number is a `Double`, a text a `String`, a Boolean, or an `XmlNodeList`).

* All the axes (but `namespace`, that is empty), the tests `name`, `*`, `p:*`, `text()`, `comment()`, `processing-instruction()`, `node()`, the
  predicates, `//`, `.`, `..`, `@`, the union `|`, the operators `or and = != < <= > >= + - * div mod`, and the functions `last position count
  local-name namespace-uri name string concat starts-with contains substring-before substring-after substring string-length normalize-space translate
  boolean not true false number sum floor ceiling round`. The results are in the order of the document.
* A name that has a prefix needs a namespace manager that knows it (else `XmlException`); a name that has none is in no namespace, even in a document that
  has a default namespace (use a prefix of the manager for it). The declarations of the namespaces are not attributes for `@*`.
* Not there: the variables (`$x`), `id()`, `lang()`, the namespace nodes, the functions of the user.

## `XmlConvert`

The names (`IsName`, `IsNCName`, `IsNmToken`, `VerifyName` ..., `EncodeName`/`DecodeName` of `_x0020_`) and the values as the schema writes them
(`true`, `INF`, `NaN`, `1E20`; `ToBoolean`, `ToInt32` ..., `ToDouble`, `ToDateTime`).

## Not here

`XmlSerializer`, `XmlTextReader`/`XmlTextWriter` (use `Create`), `XmlResolver`, schemas and validation, XSLT, the events of the
document, `XPathNavigator`/`XPathDocument`, an overridable indexer (the language does not have it yet, the lists have `this[i]` only).

## LINQ to XML: `System.Text.Xml.Linq`

`XDocument`, `XElement`, `XAttribute`, `XName`, `XNamespace`, `XText`, `XCData`, `XComment`, `XProcessingInstruction`, `XDocumentType`, `XDeclaration`,
`LoadOptions`, `SaveOptions`, the names and the members of System.Xml.Linq.

```
XNamespace ns = "http://example.com/ns";
XElement library = new XElement(ns + "library",
    new XAttribute("name", "City"),
    new XElement(ns + "book", new XAttribute("id", 1), new XElement(ns + "title", "April"), new XElement(ns + "price", 12.5)));

var titles = library.Elements(ns + "book").Where(b => (Double)b.Element(ns + "price") < 20).Select(b => (String)b.Element(ns + "title"));
library.Element(ns + "book").SetAttributeValue("id", 2);
String text = library.ToString();                 // indented; ToString(SaveOptions.DisableFormatting) is on one line
XElement back = XElement.Parse(text);             // XDocument.Parse / Load(path | Stream | TextReader | XmlReader)
```

* A `String` is an `XName` (`"a"`, or `"{http://ns}a"`), `ns + "a"` is the name in a namespace; the same name is the same object. The content of an element
  is made of nodes, strings (joined to the text before them), attributes, sequences of them (`IEnumerable`, arrays), and any other object (its text:
  `true`, `1.5`, the dates as ISO 8601). A node that has a parent is copied when it is added.
* The queries: `Elements()`, `Elements(name)`, `Element(name)`, `Descendants()`, `DescendantNodes()`, `Nodes()`, `Attributes()`, `Ancestors()`,
  `ElementsAfterSelf()` ..., and the same ones on a sequence (`doc.Descendants("item").Elements("price")`), `InDocumentOrder()`, `Remove()` of a sequence.
  The sequences are lists that are made when the method is called (not lazy).
* The changes: `Add`, `AddFirst`, `AddAfterSelf`, `AddBeforeSelf`, `Remove`, `ReplaceWith`, `ReplaceAll`, `ReplaceNodes`, `RemoveNodes`, `RemoveAll`,
  `SetValue`, `Value =`, `SetAttributeValue`, `SetElementValue`.
* The conversions `(String)`, `(Int32)`, `(Int64)`, `(Double)`, `(Decimal)`, `(Boolean)`, `(DateTime)` of an element or an attribute, and the nullable ones
  (`(Int32?)element` is null for a null element). `GetNamespaceOfPrefix`, `GetPrefixOfNamespace`, `GetDefaultNamespace`.
* `XNode.DeepEquals`, `WriteTo(XmlWriter)`; the documents `Save` with the declaration. Reading uses `XmlReader` (the entities of the DTD are expanded; the
  whitespace between the elements is dropped unless `LoadOptions.PreserveWhitespace`), writing uses `XmlWriter`.
* Not there: the events of change (`Changed`), annotations, line information, `XStreamingElement`, `CreateReader`, `System.Xml.XPath.Extensions`
  (`XPathSelectElement`: use `XmlDocument` for the XPath), XSLT, XML Schema (XSD).
* `Linq.Enumerable` has `OfType<T>` and `Cast<T>` now (of a sequence of objects: `IEnumerable<out T>` makes a sequence of a class type one of `Object`).

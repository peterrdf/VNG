using System.Collections.Generic;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Xml;

namespace VNGPortal.Workflows;

[XmlRoot("workflow")]
public class Workflow
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    [XmlElement("name")]
    public string Name { get; set; } = string.Empty;

    [XmlElement("description")]
    public string Description { get; set; } = string.Empty;

    [XmlArray("steps")]
    [XmlArrayItem("step")]
    public List<Step> Steps { get; set; } = new List<Step>();
}

public class Step
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    [XmlElement("name")]
    public string Name { get; set; } = string.Empty;

    [XmlElement("description")]
    public string Description { get; set; } = string.Empty;

    [XmlElement("type")]
    public string Type { get; set; } = string.Empty;

    [XmlElement("parameters")]
    public ParameterDictionary Parameters { get; set; } = new ParameterDictionary();
}

public class SPARQLQueryElement
{
    /// <summary>Attributes of the &lt;query&gt; element, e.g. uri.</summary>
    [XmlIgnore]
    public AttributeDictionary Attributes { get; set; } = new AttributeDictionary();

    [XmlAnyAttribute]
    public XmlAttribute[] XmlAttributes
    {
        get => Attributes.ToXmlAttributes();
        set => Attributes = AttributeDictionary.FromXmlAttributes(value);
    }

    /// <summary>Inline query (text/CDATA), if any.</summary>
    [XmlText]
    public string Text { get; set; } = string.Empty;

    public static SPARQLQueryElement FromXml(XElement? e)
    {
        var result = new SPARQLQueryElement();
        if (e == null)
        {
            return result;
        }

        result.Text = e.Value;
        foreach (var attribute in e.Attributes().Where(a => !a.IsNamespaceDeclaration))
        {
            result.Attributes[attribute.Name.LocalName] = attribute.Value;
        }

        return result;
    }
}

[XmlRoot("sparql")]
public class SPARQLQuery
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    [XmlElement("description")]
    public string? Description { get; set; } = null;

    [XmlElement("query")]
    public SPARQLQueryElement QueryElement { get; set; } = new SPARQLQueryElement();

    /// <summary>Inline query text.</summary>
    [XmlIgnore]
    public string Query
    {
        get => QueryElement.Text.Trim();
        set => QueryElement.Text = value;
    }

    /// <summary>Value of &lt;query uri="..."&gt;, if any.</summary>
    [XmlIgnore]
    public string? QueryUri => QueryElement.Attributes.GetValueOrDefault("uri");

    /// <summary>Typed parameters from the Turtle format (sp:parameters).</summary>
    [XmlIgnore]
    public List<SPARQLQueryParameter> ParameterList { get; set; } = new();
}

public class SHACLShapeElement
{
    /// <summary>Attributes of the &lt;shape&gt; element, e.g. uri.</summary>
    [XmlIgnore]
    public AttributeDictionary Attributes { get; set; } = new AttributeDictionary();

    [XmlAnyAttribute]
    public XmlAttribute[] XmlAttributes
    {
        get => Attributes.ToXmlAttributes();
        set => Attributes = AttributeDictionary.FromXmlAttributes(value);
    }

    /// <summary>Inline shape (text/CDATA), if any.</summary>
    [XmlText]
    public string Text { get; set; } = string.Empty;
}

[XmlRoot("shacl")]
public class SHACLShape
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    public string? Description { get; set; } = null;

    [XmlElement("shape")]
    public SHACLShapeElement ShapeElement { get; set; } = new SHACLShapeElement();

    [XmlIgnore]
    public string Shape
    {
        get => ShapeElement.Text.Trim();
        set => ShapeElement.Text = value;
    }

    [XmlIgnore]
    public string? ShapeUri => ShapeElement.Attributes.GetValueOrDefault("uri");

    /// <summary>Typed parameters from the Turtle format (sp:parameters).</summary>
    [XmlIgnore]
    public List<SHACLShapeParameter> ParameterList { get; set; } = new();
}

/// <summary>
/// A typed shape parameter from the Turtle format. A "template" parameter replaces the matches of <see cref="RegExpr"/> in the shape text.
/// </summary>
public class SHACLShapeParameter
{
    /// <summary>"template".</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Name of the workflow variable that provides the value (used when <see cref="Value"/> is empty).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Fixed value, if any.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Regular expression that finds the placeholder in the shape text.</summary>
    public string RegExpr { get; set; } = string.Empty;

    /// <summary>Named group of <see cref="RegExpr"/> that is replaced by the value (whole match if empty).</summary>
    public string RegExprGroup { get; set; } = string.Empty;

    /// <summary>Placeholder in the shape text.</summary>
    public string Target { get; set; } = string.Empty;
}

[XmlRoot("shacl")]
public class SHACLValidation
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    public string? Description { get; set; } = null;

    [XmlElement("shape")]
    public SHACLShapeElement ShapeElement { get; set; } = new SHACLShapeElement();

    [XmlIgnore]
    public string Shape
    {
        get => ShapeElement.Text.Trim();
        set => ShapeElement.Text = value;
    }

    [XmlIgnore]
    public string? ShapeUri => ShapeElement.Attributes.GetValueOrDefault("uri");

    [XmlElement("parameters")]
    public ParameterDictionary Parameters { get; set; } = new ParameterDictionary();

    [XmlArray("views")]
    [XmlArrayItem("view")]
    public List<SHACLView> Views { get; set; } = new();
}

[XmlRoot("sparql")]
public class SPARQLGeometryQuery : SPARQLQuery
{
    public static SPARQLGeometryQuery FromXml(XElement e)
    {
        var parameters = new ParameterDictionary();
        var parametersElement = e.Element("parameters");
        if (parametersElement != null)
        {
            foreach (var p in parametersElement.Elements())
            {
                parameters[p.Name.LocalName] = p.Value.Trim();
            }
        }

        return new SPARQLGeometryQuery
        {
            Id = e.Element("id")?.Value.Trim() ?? "",
            QueryElement = SPARQLQueryElement.FromXml(e.Element("query")),
            GeometryVariable = e.Element("geometryVariable")?.Value.Trim() ?? "",
            ZoomTo = e.Element("zoomTo")?.Value.Trim().ToLower() == "true"
        };
    }

    [XmlElement("geometryVariable")]
    public string GeometryVariable { get; set; } = string.Empty;

    [XmlElement("zoomTo")]
    public bool ZoomTo { get; set; } = false;
}

[XmlRoot("sparql")]
public class SPARQLVariableQuery : SPARQLQuery
{
    [XmlElement("valueVariable")]
    public string ValueVariable { get; set; } = string.Empty;

    [XmlElement("valueVariableLabel")]
    public string ValueVariableLabel { get; set; } = string.Empty;    

    public static SPARQLVariableQuery FromXml(XElement e)
    {
        var parameters = new ParameterDictionary();
        var parametersElement = e.Element("parameters");
        if (parametersElement != null)
        {
            foreach (var p in parametersElement.Elements())
            {
                parameters[p.Name.LocalName] = p.Value.Trim();
            }
        }

        return new SPARQLVariableQuery
        {
            Id = e.Element("id")?.Value.Trim() ?? "",
            QueryElement = SPARQLQueryElement.FromXml(e.Element("query")),
            ValueVariable = e.Element("valueVariable")?.Value.Trim() ?? "",
            ValueVariableLabel = e.Element("valueVariableLabel")?.Value.Trim() ?? ""
        };
    }
}

public class SHACLView
{
    [XmlElement("id")]
    public string Id { get; set; } = string.Empty;

    [XmlElement("type")]
    public string Type { get; set; } = string.Empty;

    [XmlElement("visualization")]
    public string Visualization { get; set; } = string.Empty;

    [XmlArray("queries")]
    [XmlArrayItem("sparql")]
    public List<SPARQLQuery> Queries { get; set; } = new();
}

/// <summary>
/// A typed query parameter from the Turtle format, e.g. type="geometry" value="base64Data".
/// </summary>
public class SPARQLQueryParameter
{
    /// <summary>"template", "geometry" or "ui".</summary>
    public string Type { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    /// <summary>Template parameter: regular expression applied to the violation messages.</summary>
    public string RegExpr { get; set; } = string.Empty;

    /// <summary>Template parameter: named group of <see cref="RegExpr"/> that provides the value.</summary>
    public string RegExprGroup { get; set; } = string.Empty;

    /// <summary>Template parameter: placeholder in the query text that is replaced.</summary>
    public string Target { get; set; } = string.Empty;
}
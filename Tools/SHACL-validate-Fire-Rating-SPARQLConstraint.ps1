<# PowerShell 7.*
Console Output
.\SHACL-validate-IfcWalls-SPARQLConstraint.ps1 -DatasetName "test1"

FilePath Output
.\SHACL-validate-IfcWalls-SPARQLConstraint.ps1 -DatasetName "test1" > validation-results.txt

Console and FilePath Output
.\SHACL-validate-IfcWalls-SPARQLConstraint.ps1 -DatasetName "test1" | Tee-Object -FilePath validation-results.txt
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$DatasetName
)
$fusekiBase = "http://localhost:3030"
$graphUri = "default"

# SHACL shapes in Turtle format
$shapesBody = @"
@prefix sh:      <http://www.w3.org/ns/shacl#> .
@prefix geom:    <https://vng.nl/geometry/> .
@prefix rdf:     <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
@prefix xsd:     <http://www.w3.org/2001/XMLSchema#> .
@prefix ifc:     <https://standards.buildingsmart.org/IFC/DEV/IFC4/ADD2/OWL#> .
@prefix express: <https://w3id.org/express#> .

geom:FireRatingShape
    a sh:NodeShape ;
    sh:targetClass ifc:IfcPropertySingleValue ;

    sh:sparql [
        sh:prefixes [
            sh:declare [
                sh:prefix "ifc" ;
                sh:namespace "https://standards.buildingsmart.org/IFC/DEV/IFC4/ADD2/OWL#"^^xsd:anyURI
            ] ;
            sh:declare [
                sh:prefix "express" ;
                sh:namespace "https://w3id.org/express#"^^xsd:anyURI
            ]
        ] ;
        sh:select """
            SELECT `$this ?value ?globalId
            WHERE {
                `$this ifc:name_IfcProperty/express:hasString ?name ;
                      ifc:nominalValue_IfcPropertySingleValue/express:hasString ?value .
                FILTER(LCASE(STR(?name)) IN ("firerating", "fire rating"))
                FILTER(!REGEX(UCASE(REPLACE(STR(?value), " ", "")), "^(REI|RE|EI|R|E|I|W)(-?M)?-?[0-9]+"))

                ?pset ifc:hasProperties_IfcPropertySet `$this .
                ?rel  ifc:relatingPropertyDefinition_IfcRelDefinesByProperties ?pset ;
                      ifc:relatedObjects_IfcRelDefinesByProperties ?element .
                ?element ifc:globalId_IfcRoot/express:hasString ?globalId .
            }
        """ ;
        sh:message "REVIEW_REQUIRED: fire rating '{?value}' is not readable (expected EN 13501-2, e.g. 'REI 60'). GlobalId: {?globalId}" ;
    ] ;
    sh:severity sh:Violation .
"@

# Validate using Fuseki's SHACL endpoint
$uri = "$fusekiBase/$DatasetName/shacl?graph=$graphUri"

$response = Invoke-RestMethod -Uri $uri `
    -Method Post `
    -ContentType "text/turtle" `
    -Body $shapesBody

$response
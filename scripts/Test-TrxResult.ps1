[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $Path
)

$ErrorActionPreference = 'Stop'

$document = [System.Xml.XmlDocument]::new()
$reader = [System.Xml.XmlReader]::Create((Get-Item -LiteralPath $Path).FullName)
try {
    $document.Load($reader)
} finally {
    $reader.Dispose()
}

$namespaces = [System.Xml.XmlNamespaceManager]::new($document.NameTable)
$namespaces.AddNamespace('trx', 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
$summaries = $document.SelectNodes('/trx:TestRun/trx:ResultSummary', $namespaces)
if ($summaries.Count -ne 1) {
    throw "Expected one TRX result summary. File: $Path"
}

$summary = $summaries[0]
$counterNodes = $summary.SelectNodes('trx:Counters', $namespaces)
if ($counterNodes.Count -ne 1) {
    throw "Expected one set of TRX counters. File: $Path"
}

$counts = @{}
foreach ($name in @('total', 'executed', 'passed', 'failed')) {
    $count = 0
    $value = $counterNodes[0].GetAttribute($name)
    if (-not [int]::TryParse($value, [Globalization.NumberStyles]::None,
            [Globalization.CultureInfo]::InvariantCulture, [ref] $count)) {
        throw "Expected a non-negative integer for the TRX '$name' counter. File: $Path"
    }
    $counts[$name] = $count
}

if ($counts.executed -eq 0) {
    throw "The TRX contains no executed tests. File: $Path"
}

if ($counts.executed -gt $counts.total -or ([long] $counts.passed + $counts.failed) -ne $counts.executed) {
    throw "The TRX test counts are inconsistent. File: $Path"
}

$outcome = $summary.GetAttribute('outcome')
if ($counts.failed -ne 0 -or $outcome -cnotin @('Completed', 'Passed')) {
    throw "The TRX run did not complete successfully. Outcome: '$outcome'. Failed: $($counts.failed). File: $Path"
}

'TRX totals | total {0}, executed {1}, passed {2}, failed {3}' -f $counts.total, $counts.executed, $counts.passed, $counts.failed

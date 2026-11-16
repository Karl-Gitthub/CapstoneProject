# Run only the child process created here. A timeout never targets unrelated applications.
function Invoke-CapstoneProcess {
    param([Parameter(Mandatory)][string]$ApplicationPath,[string[]]$Arguments=@(),[int]$TimeoutSeconds=120,[string]$LogDirectory)
    if (!(Test-Path -LiteralPath $ApplicationPath -PathType Leaf)) { throw 'Application executable was not found.' }
    if (!$LogDirectory) { $LogDirectory=Join-Path ([IO.Path]::GetTempPath()) ('capstone-process-'+[Guid]::NewGuid().ToString('N')) }
    [void][IO.Directory]::CreateDirectory($LogDirectory)
    $stdout=Join-Path $LogDirectory 'output.log'
    $stderr=Join-Path $LogDirectory 'error.log'
    $quoted=@($Arguments | ForEach-Object { if($_.Contains('"')){throw 'Invalid quote in process argument.'}; '"'+$_+'"' })
    $start=@{FilePath=$ApplicationPath;WindowStyle='Hidden';PassThru=$true;RedirectStandardOutput=$stdout;RedirectStandardError=$stderr}
    if($quoted.Count){$start.ArgumentList=$quoted}
    $child=Start-Process @start
    try {
        $null=$child.Handle
        if(!$child.WaitForExit($TimeoutSeconds*1000)) {
            $child.Kill(); $child.WaitForExit()
            throw "Application operation timed out. No other process was stopped. Preserve the database set and inspect $LogDirectory before retrying."
        }
        $child.WaitForExit()
        if($child.ExitCode -ne 0) { throw "Application operation failed (exit $($child.ExitCode)). Inspect $LogDirectory. Existing files must not be mixed with a different backup set." }
        [pscustomobject]@{ExitCode=$child.ExitCode;OutputLog=$stdout;ErrorLog=$stderr}
    } finally { $child.Dispose() }
}

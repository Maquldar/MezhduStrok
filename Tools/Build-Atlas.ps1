param([Parameter(Mandatory=$true)][string]$WebViewSdk)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=Join-Path $root 'Build\Integrated'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
node (Join-Path $PSScriptRoot 'atlas-package.cjs')
if ($LASTEXITCODE) { throw 'Atlas build failed' }
foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll'){
    Copy-Item -LiteralPath (Join-Path $WebViewSdk "lib\net462\$name") -Destination $out
}
Copy-Item -LiteralPath (Join-Path $WebViewSdk 'runtimes\win-x64\native\WebView2Loader.dll') -Destination $out
foreach($notice in 'LICENSE.txt','NOTICE.txt'){
    Copy-Item -LiteralPath (Join-Path $WebViewSdk $notice) -Destination (Join-Path $out "WebView2-$notice")
}
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$out\Microsoft.Web.WebView2.Core.dll" "/r:$out\Microsoft.Web.WebView2.WinForms.dll" "/out:$out\MezhduStrok.exe" (Join-Path $PSScriptRoot 'AtlasWindow.cs')
if ($LASTEXITCODE) { throw 'Windows compilation failed' }

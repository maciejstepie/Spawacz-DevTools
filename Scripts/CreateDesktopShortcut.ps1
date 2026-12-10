param(
	[Parameter(Mandatory = $true)][string]$Target,
	[string]$Name = "Spawacz DevTools"
)

$desktop = [Environment]::GetFolderPath("Desktop")
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut((Join-Path $desktop "$Name.lnk"))
$link.TargetPath = $Target
$link.WorkingDirectory = Split-Path $Target
$link.IconLocation = "$Target,0"
$link.Save()

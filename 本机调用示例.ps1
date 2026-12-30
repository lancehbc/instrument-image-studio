param(
 [ValidateSet('cutout','orient','trim','background')][string]$Action='trim',
 [string]$Folder='订单01',
 [ValidateRange(1024,65535)][int]$Port=18762
)
$ErrorActionPreference='Stop'
$secret=Read-Host '请输入本次服务密钥' -AsSecureString
$cred=[System.Net.NetworkCredential]::new('', $secret)
$client=[System.Net.WebClient]::new()
try {
 $client.Proxy=$null
 $client.Encoding=[System.Text.Encoding]::UTF8
 $client.Headers['Authorization']='Bearer '+$cred.Password
 $client.Headers['Content-Type']='application/json'
 $uri="http://127.0.0.1:$Port/v1/jobs"
 $body=ConvertTo-Json -Compress -InputObject @{action=$Action;folder=$Folder}
 $task=ConvertFrom-Json -InputObject ($client.UploadString($uri,'POST',$body))
 do {
  Start-Sleep -Seconds 2
  $result=ConvertFrom-Json -InputObject ($client.DownloadString("$uri/"+$task.id))
  Write-Output $result.status
 }while($result.status -in 'queued','running')
 $result
}finally{
 $client.Dispose()
 $secret.Dispose()
}

# TimeScope Service MSI 构建脚本

Write-Host "=== TimeScope Service MSI 构建 ===" -ForegroundColor Green

# 1. 构建 Service 项目
Write-Host "`n步骤 1/3: 构建 Service..." -ForegroundColor Yellow
Set-Location "..\..\src\TimeScope.Service"
dotnet publish -c Release -r win-x64 --self-contained false

if ($LASTEXITCODE -ne 0) {
    Write-Host "构建失败！" -ForegroundColor Red
    exit 1
}

# 2. 返回安装器目录
Set-Location "..\..\installers\Service"

# 3. 使用 Wix 构建 MSI
Write-Host "`n步骤 2/3: 生成 MSI..." -ForegroundColor Yellow
wix build Product.wxs -out TimeScope.Service.msi

if ($LASTEXITCODE -ne 0) {
    Write-Host "MSI 生成失败！" -ForegroundColor Red
    Write-Host "请确保已安装 Wix Toolset v4: dotnet tool install --global wix" -ForegroundColor Yellow
    exit 1
}

# 4. 完成
Write-Host "`n步骤 3/3: 完成！" -ForegroundColor Green
Write-Host "MSI 文件位置: $(Get-Location)\TimeScope.Service.msi" -ForegroundColor Cyan
Write-Host "`n安装命令（需管理员权限）：" -ForegroundColor Yellow
Write-Host "  msiexec /i TimeScope.Service.msi /qb" -ForegroundColor White


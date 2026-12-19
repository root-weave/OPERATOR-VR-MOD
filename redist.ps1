$zip = "C:\Users\aqua\Desktop\OPERATOR VR MOD\OPERATOR-VR-MOD-v1.4.0"
Remove-Item -Recurse -Force $zip -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path "$zip\plugins" | Out-Null
New-Item -ItemType Directory -Force -Path "$zip\plugins_x86_64" | Out-Null

Copy-Item "C:\Users\aqua\Desktop\OPERATOR VR MOD\OPERATOR-VR-MOD-main\bin\Release\net6.0\OperatorVR.dll" "$zip\plugins\"
Copy-Item "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Managed\Unity.XR.Management.dll" "$zip\plugins\"
Copy-Item "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Managed\Unity.XR.OpenXR.dll" "$zip\plugins\"
Copy-Item "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Managed\Unity.XR.CoreUtils.dll" "$zip\plugins\"
Copy-Item "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Plugins\x86_64\UnityOpenXR.dll" "$zip\plugins_x86_64\"
Copy-Item "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Plugins\x86_64\openxr_loader.dll" "$zip\plugins_x86_64\"   
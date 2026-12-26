#!/usr/bin/env bash
# Compila cada módulo del juego con las librerías de Unity y corre las pruebas que no necesitan el editor abierto.
# No sustituye a la compilación con Unity: URP y el sistema de entrada se revisan con declaraciones mínimas (Firmas*.cs).
set -uo pipefail
D=/opt/unity/Editor/Data
[ -d "$D" ] || D=$(dirname "$(find / -type d -name Managed -path '*Editor/Data*' 2>/dev/null | head -1)")
CSC=$(find "$D" -name csc.dll | head -1)
DOTNET=$(find "$D" -type f -name dotnet -perm -u+x | head -1)
PKG=$(find "$D" -type d -name BuiltInPackages | head -1)
NUNIT=$(find "$D" -name nunit.framework.dll | head -1)
echo "csc=$CSC"; echo "dotnet=$DOTNET"; echo "paquetes=$PKG"; echo "nunit=$NUNIT"
O=/tmp/salida; mkdir -p $O; S=Assets/MysteryHunt; H=Herramientas/Revision
NS=$(find "$D" -name netstandard.dll -path '*ref/2.1*' | head -1)
SHIMS=$(find "$D" -type d -path '*NetStandard/compat*' -name netfx | grep 2.1 | head -1)
BASE="-r:$NS"; for f in ${SHIMS:+$SHIMS/*.dll}; do BASE="$BASE -r:$f"; done
ENG=""; for f in $D/Managed/UnityEngine/UnityEngine*.dll; do ENG="$ENG -r:$f"; done
EDI=""; for f in $D/Managed/UnityEngine/UnityEditor*.dll; do EDI="$EDI -r:$f"; done
DEF="UNITY_6000_3;UNITY_6000;UNITY_6000_0_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2022_3_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_5_3_OR_NEWER;UNITY_ANDROID;ENABLE_INPUT_SYSTEM;UNITY_INCLUDE_TESTS;PACKAGE_PHYSICS;PACKAGE_ANIMATION;PACKAGE_UITOOLKIT"
mal=0
compilar() { # nombre, opciones, archivos...
  local n=$1 op=$2; shift 2
  if "$DOTNET" "$CSC" -nologo -noconfig -nostdlib+ -target:library -langversion:9.0 -define:"$DEF" -warn:4 -nowarn:1701,1702 -out:$O/$n.dll $BASE $op "$@" > $O/$n.log 2>&1
  then echo "OK     $n ($(grep -c warning $O/$n.log) avisos)"; [[ $n == MysteryHunt* ]] && grep warning $O/$n.log | head -20
  else echo "ERROR  $n"; grep -E 'error' $O/$n.log | head -40; mal=1; fi; }
J="-r:$O/MysteryHunt.Core.dll"; U="-r:$O/UnityEngine.UI.dll"; R="-r:$O/FirmasURP.dll -r:$O/FirmasEntrada.dll"
compilar UnityEngine.UI "$ENG -unsafe -nowarn:618,649,169,414" $(find $PKG/com.unity.ugui/Runtime/UGUI -name '*.cs')
compilar FirmasURP "$ENG" $H/FirmasURP.cs
compilar FirmasEntrada "$ENG $U" $H/FirmasEntrada.cs
compilar MysteryHunt.Core "" $(find $S/Scripts/Core -name '*.cs')
compilar MysteryHunt.Gameplay "$ENG $J $R" $(find $S/Scripts/Gameplay -name '*.cs')
G="-r:$O/MysteryHunt.Gameplay.dll"
compilar MysteryHunt.UI "$ENG $J $G $U $R" $(find $S/Scripts/UI -name '*.cs')
compilar MysteryHunt.App "$ENG $J $G $U $R -r:$O/MysteryHunt.UI.dll" $(find $S/Scripts/App -name '*.cs')
compilar MysteryHunt.EditorTools "$ENG $EDI $J $G $R -r:$O/MysteryHunt.App.dll" $(find $S/Scripts/Editor -name '*.cs')
compilar MysteryHunt.Tests "$ENG $J $G -r:$NUNIT" $(find $S/Tests -name '*.cs')

echo "--- Las firmas de URP y entrada existen en los paquetes reales"
URP=$PKG/com.unity.render-pipelines.universal/Runtime/Data/UniversalRenderPipelineAsset.cs
for m in renderScale msaaSampleCount shadowDistance shadowCascadeCount maxAdditionalLightsCount supportsHDR; do
  l=$(grep -nE "public (bool|float|int) $m\b" -A 12 $URP | grep -E "public|set" | tr -s ' ' | tr '\n' ' '); echo "$m: ${l:-NO ENCONTRADO}"; [ -n "$l" ] || mal=1; done
grep -n "public static UniversalRenderPipelineAsset Create" $URP || mal=1

echo "--- Pruebas"
compilar Corredor "" $H/Corredor.cs
V=$("$DOTNET" --list-runtimes | grep NETCore.App | tail -1 | awk '{print $2}'); echo "runtime $V"
cat > $O/Corredor.runtimeconfig.json <<X
{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"$V"}}}
X
"$DOTNET" "$CSC" -nologo -noconfig -nostdlib+ -target:exe $BASE -out:$O/Corredor.dll $H/Corredor.cs
cp $D/Managed/UnityEngine/UnityEngine*.dll "$NUNIT" $O/
"$DOTNET" $O/Corredor.dll $O/MysteryHunt.Tests.dll $S || mal=1
exit $mal

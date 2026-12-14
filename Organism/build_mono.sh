#!/bin/bash
# Сборка и запуск тестов под Mono (для проверки на Linux). В Windows используйте Visual Studio.
set -e
cd "$(dirname "$0")"; mkdir -p bin
mcs -target:library -out:bin/Organism.Core.dll -r:System.Drawing.dll Organism.Core/*.cs
mcs -target:winexe  -out:bin/Organism.exe -r:bin/Organism.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll Organism.Game/*.cs
mcs -target:exe     -out:bin/Organism.Tests.exe -r:bin/Organism.Core.dll Organism.Tests/*.cs
mono bin/Organism.Tests.exe

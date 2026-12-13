#!/bin/bash
# local compile check with Mono (SQLite calls mapped to Mono.Data.Sqlite) 
set -e
cd /home/claude/work && rm -rf lb && mkdir lb && cp -r proj/CourseStudentRegistration lb/src && cd lb/src
find . -name '*.cs' -exec sed -i 's/using System\.Data\.SQLite;/using Mono.Data.Sqlite;/; s/SQLiteConnection/SqliteConnection/g; s/SQLiteCommand/SqliteCommand/g; s/SQLiteTransaction/SqliteTransaction/g' {} +
mcs -debug -target:winexe -out:../app.exe -langversion:7 -r:System.Windows.Forms -r:System.Drawing -r:System.Data -r:Mono.Data.Sqlite -r:System.Core -r:Microsoft.CSharp \
 -resource:Resources/Fonts/Vazirmatn-400.ttf,Fonts.Vazirmatn-400.ttf -resource:Resources/Fonts/Vazirmatn-700.ttf,Fonts.Vazirmatn-700.ttf -resource:Resources/Fonts/Vazirmatn-800.ttf,Fonts.Vazirmatn-800.ttf -resource:Resources/app.ico,App.ico \
 $(find . -name '*.cs') "$@"

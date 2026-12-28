#!/bin/bash
# ./esculpir.sh Archivo [filtros] [--detalle]   compila solo Modelos/Archivo.cs y esculpe
cd "$(dirname "$0")"; g=$1; shift
dotnet build -c Release -p:Solo=$g -v q 2>&1 | grep -E "error" | sort -u | head -20
./bin/$g/Release/net11.0/Escultor.exe "$@"

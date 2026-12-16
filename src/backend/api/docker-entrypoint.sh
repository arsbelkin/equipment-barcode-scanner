#!/bin/sh
set -eu

./efbundle
exec dotnet EquipmentScanner.dll

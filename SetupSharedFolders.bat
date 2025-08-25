#!/bin/sh
cd "$(dirname "$0")"
mklink /J "trubase_ui/Assets/Shared" Shared
mklink /J "trubase_robot/Assets/Shared" Shared
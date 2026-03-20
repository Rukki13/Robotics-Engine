#!/bin/bash

file_name="/home/truphysics/playpath.txt"

while true
do
	if [ -e $file_name ]
	then
		value=$(cat $file_name)
		echo "Playing $value"
		play "$value"
		rm $file_name
	fi
	sleep 0.5
done



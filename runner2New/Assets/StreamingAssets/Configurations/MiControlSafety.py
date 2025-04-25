# -*- coding: utf-8 -*-
#==============================================================================
#                  Copyright(c) 1997-2024 by miControl(R). All rights reserved.
#
# System   : mcTools V1.12.10.00
# Company  : miControl(R)
#
# Date Time: 01.02.2024 18:12:18
#==============================================================================


from _pymc_builtins_ import *


#- main loop ------------------------------------------------------------------
ludfObj = 0
timestamp = Clock()
while 1:
   if DiffClock(timestamp) > 300:
      timestamp = Clock()
      udfObj = Gp(0x3150,0x00)
      if ludfObj != udfObj:
         ludfObj = udfObj
      else :
         Sp(0x3300, 0x00, 0)
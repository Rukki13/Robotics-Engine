/PROG  TRUCMD
/ATTR
OWNER		= MNEDITOR;
COMMENT		= "TruBase Motion";
PROG_SIZE	= 0;
CREATE		= DATE 03-23-26  TIME 20:00:00;
MODIFIED	= DATE 03-23-26  TIME 20:00:00;
FILE_NAME	= ;
VERSION		= 0;
LINE_COUNT	= 50;
MEMORY_SIZE	= 0;
PROTECT		= READ_WRITE;
TCD:  STACK_SIZE	= 0,
      TASK_PRIORITY	= 50,
      TIME_SLICE	= 0,
      BUSY_LAMP_OFF	= 0,
      ABORT_REQUEST	= 0,
      PAUSE_REQUEST	= 0;
DEFAULT_GROUP	= 1,*,*,*,*;
CONTROL_CODE	= 00000000 00000000;
/MN
   1:  LBL[1] ;
   2:  F[8]=(ON) ;
   3:  IF (F[4]=ON),F[4]=(OFF) ;
   4:  IF (F[3]=ON),F[3]=(OFF) ;
   5:  IF (F[6]=ON),F[6]=(OFF) ;
   6:  IF (F[1]=OFF),JMP LBL[10] ;
   7:  R[6]=1 ;
   8:  F[1]=(OFF) ;
   9:  IF (R[1]=1),JMP LBL[2] ;
  10:  IF (R[1]=2),JMP LBL[3] ;
  11:  IF (R[1]=3),JMP LBL[4] ;
  12:  IF (R[1]=4),JMP LBL[5] ;
  13:  IF (R[1]=5),JMP LBL[6] ;
  14:  IF (R[1]=6),JMP LBL[7] ;
  15:  R[6]=3 ;
  16:  R[7]=(-1) ;
  17:  JMP LBL[10] ;
  18:  LBL[2] ;
  19:  J PR[1] R[3]% FINE ;
  20:  R[6]=2 ;
  21:  F[2]=(ON) ;
  22:  JMP LBL[10] ;
  23:  LBL[3] ;
  24:  L PR[1] R[3]mm/sec FINE ;
  25:  R[6]=2 ;
  26:  F[2]=(ON) ;
  27:  JMP LBL[10] ;
  28:  LBL[4] ;
  29:  IF (F[5]=OFF),JMP LBL[10] ;
  30:  J PR[2] R[3]% CNT100 ;
  31:  R[6]=2 ;
  32:  F[2]=(ON) ;
  33:  JMP LBL[10] ;
  34:  LBL[5] ;
  35:  IF (F[5]=OFF),JMP LBL[10] ;
  36:  L PR[2] R[3]mm/sec CNT100 ;
  37:  R[6]=2 ;
  38:  F[2]=(ON) ;
  39:  JMP LBL[10] ;
  40:  LBL[6] ;
  41:  R[6]=2 ;
  42:  F[2]=(ON) ;
  43:  JMP LBL[10] ;
  44:  LBL[7] ;
  45:  F[5]=(OFF) ;
  46:  R[6]=0 ;
  47:  LBL[10] ;
  48:  WAIT   .05(sec) ;
  49:  JMP LBL[1] ;
/POS
/END

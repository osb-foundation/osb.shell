# 98-history-tester-reload2: Test tester user history reload
nologin
expect login:
sendlf tester
expect Password:
sendlf pw
prompt
send ECHO tester1
prompt
send LOGOUT
expect login:
sendlf tester
expect Password:
sendlf pw
prompt
send HISTORY
prompt
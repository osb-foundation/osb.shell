# 95-history-tester: Test tester user history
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
sendlf root
prompt
send DIR A:\OSB
prompt
# 94-history-per-user: Test per-user history isolation
nologin
expect login:
sendlf tester
expect Password:
sendlf pw
prompt
send ECHO tester1
prompt
send DIR
prompt
send LOGOUT
expect login:
sendlf root
prompt
send DIR
prompt
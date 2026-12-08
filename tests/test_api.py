import json, urllib.request

B="http://localhost:5000"
def call(method, path, body=None, token=None):
    req=urllib.request.Request(B+path, method=method, data=json.dumps(body).encode() if body is not None else None,
        headers={"Content-Type":"application/json", **({"Authorization":f"Bearer {token}"} if token else {})})
    try:
        with urllib.request.urlopen(req) as r: return r.status, json.loads(r.read() or b"null")
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read() or b"{}")

results=[]
def check(name, cond, extra=""):
    results.append((name, cond, extra)); print(("PASS " if cond else "FAIL ")+name, extra)

s,admin=call("POST","/api/auth/login",{"email":"admin@bountyhub.local","password":"Admin@123"}); check("admin login", s==200 and admin["role"]=="Admin")
s,comp=call("POST","/api/auth/login",{"email":"company@bountyhub.local","password":"User@123"}); check("company login", s==200)
s,dev=call("POST","/api/auth/login",{"email":"ahmed@bountyhub.local","password":"User@123"}); check("dev login", s==200)
s,sara=call("POST","/api/auth/login",{"email":"sara@bountyhub.local","password":"User@123"}); check("sara login", s==200)
AT,CT,DT,ST=admin["token"],comp["token"],dev["token"],sara["token"]
s,hosp=call("POST","/api/auth/login",{"email":"hospital@bountyhub.local","password":"User@123"}); HT=hosp["token"]

s,probs=call("GET","/api/problems"); check("public problems = 6 funded", s==200 and len(probs)==6, f"got {len(probs) if isinstance(probs,list) else probs}")
check("escrow badge flag on all", all(p["escrowVerified"] for p in probs))
s,projs=call("GET","/api/projects"); check("public projects = 6 approved only (PendingQC hidden)", s==200 and len(projs)==6, f"got {len(projs) if isinstance(projs,list) else projs}")
s,pend=call("GET","/api/admin/projects/pending", token=AT); check("admin QC queue = 2", s==200 and len(pend)==2, f"got {len(pend) if isinstance(pend,list) else pend}")
s,denied=call("GET","/api/admin/projects/pending", token=CT); check("non-admin blocked from admin (403)", s==403, f"got {s}")

# Privacy: sara submits to problem 2, company sees it, ahmed (other solver) must NOT see it
pid=probs[1]["id"]
s,sub=call("POST",f"/api/problems/{pid}/submissions",{"pitchText":"حل سري من سارة"}, token=ST); check("submission created private", s==200 and sub["isPrivate"]==True)
s,seen_by_creator=call("GET",f"/api/problems/{pid}/submissions", token=HT)
if not (s==200 and len(seen_by_creator)>=1):
    s,seen_by_creator=call("GET",f"/api/problems/{pid}/submissions", token=CT)
check("creator sees submission", s==200 and len(seen_by_creator)>=1, f"creatorId={probs[1].get('creatorName')}")
s,seen_by_other=call("GET",f"/api/problems/{pid}/submissions", token=DT); check("other solver sees NONE (privacy)", s==200 and len(seen_by_other)==0, f"got {len(seen_by_other) if isinstance(seen_by_other,list) else seen_by_other}")

# QC approve flow
if pend:
    s,appr=call("PATCH",f"/api/admin/projects/{pend[0]['id']}/approve", {}, token=AT); check("admin approves PendingQC project", s==200 and appr["status"]=="Approved")
    s,projs2=call("GET","/api/projects"); check("approved project now public (7)", len(projs2)==7)

# Order: company buys standard license of first project -> 15% commission math
proj=projs[0]
s,w_before=call("GET","/api/wallet", token=DT)
s,order=call("POST","/api/orders",{"projectId":proj["id"],"licenseType":"Standard","paymentMethod":"VodafoneCash"}, token=CT)
check("standard order created", s==200, str(order)[:200])
if s==200:
    check("15% fee math", abs(order["platformFee"]-round(proj["standardPrice"]*0.15,2))<0.01 and abs(order["sellerNet"]-(proj["standardPrice"]-order["platformFee"]))<0.01, f"fee={order['platformFee']} net={order['sellerNet']}")
    # dispute + admin refund
    s,disp=call("POST",f"/api/orders/{order['id']}/disputes",{"reason":"الكود لا يعمل"}, token=CT); check("dispute opened", s==200 and disp["status"]=="Open")
    s,res=call("PATCH",f"/api/admin/disputes/{disp['id']}/resolve",{"refundBuyer":True,"adminNotes":"Verified broken"}, token=AT); check("admin resolves dispute for buyer", s==200 and res["status"]=="ResolvedBuyer")

# Exclusive purchase removes project
sara_proj=[p for p in projs if p["sellerName"].startswith("سارة")]
if sara_proj:
    s,o2=call("POST","/api/orders",{"projectId":sara_proj[0]["id"],"licenseType":"Exclusive","paymentMethod":"InstaPay"}, token=CT)
    check("exclusive order created", s==200, str(o2)[:150])
    s,projs3=call("GET","/api/projects"); check("exclusive project hidden after sale", all(p["id"]!=sara_proj[0]["id"] for p in projs3))

# Escrow flow: create unfunded problem -> hidden; deposit+fund -> visible; winner payout
s,np_=call("POST","/api/problems",{"title":"مشكلة اختبار Escrow","description":"اختبار","category":"Software","bountyAmount":2000,"currency":"EGP","deadline":"2027-01-01T00:00:00Z","autoFundEscrow":False}, token=CT)
check("problem created unfunded", s==200 and np_["escrowVerified"]==False)
s,plist=call("GET","/api/problems"); check("unfunded problem hidden from public", all(p["id"]!=np_["id"] for p in plist))
s,funded=call("POST",f"/api/problems/{np_['id']}/fund-escrow",{"paymentMethod":"VodafoneCash"}, token=CT); check("escrow funding works", s==200 and funded["escrowVerified"]==True, str(funded)[:150])
s,sub2=call("POST",f"/api/problems/{np_['id']}/submissions",{"pitchText":"حل الاختبار"}, token=DT); check("dev submits to funded problem", s==200)
s,w0=call("GET","/api/wallet", token=DT)
s,win=call("POST",f"/api/problems/{np_['id']}/select-winner/{sub2['id']}", {}, token=CT); check("winner selected, problem completed", s==200 and win["status"]=="Completed")
s,w1=call("GET","/api/wallet", token=DT); check("winner paid 85% (1700 of 2000)", abs((w1["walletBalance"]-w0["walletBalance"])-1700)<0.01, f"delta={w1['walletBalance']-w0['walletBalance']}")

# Expired split: admin forces resolve on seeded problem 1 (has 2 shortlisted): fee 15% of 15000=2250, remaining 12750, 50%=6375 split /2 = 3187.5 each, refund 6375
fraud=[p for p in probs if "احتيال" in p["title"]][0]
s,exp=call("POST",f"/api/problems/{fraud['id']}/resolve-expired", {}, token=AT)
check("expired split executes", s==200, str(exp)[:250])
if s==200: check("split math: fee 2250, perSolver 3187.5, refund 6375", exp["platformFee"]==2250 and exp["paidPerSolver"]==3187.5 and exp["refundedToCreator"]==6375, str(exp))

# Wallet deposit/withdraw + analytics + swagger
s,dep=call("POST","/api/wallet/deposit",{"amount":500,"paymentMethod":"InstaPay"}, token=DT); check("deposit via InstaPay", s==200)
s,wd=call("POST","/api/wallet/withdraw",{"amount":100,"paymentMethod":"VodafoneCash"}, token=DT); check("withdraw via Vodafone Cash", s==200)
s,an=call("GET","/api/admin/analytics", token=AT); check("admin analytics", s==200 and an["totalCommissions"]>0, str(an)[:200])
import urllib.request as u
try:
    with u.urlopen(B+"/swagger/index.html") as r: check("swagger UI", r.status==200)
except Exception as e: check("swagger UI", False, str(e))

fails=[r for r in results if not r[1]]
print(f"\n=== {len(results)-len(fails)}/{len(results)} PASSED ===")

# --- Deterministic expired-split scenario (fresh, appended run) ---
print("\n--- Deterministic expired-split scenario ---")
s,p100=call("POST","/api/problems",{"title":"Split Test 10000","description":"x","category":"Software","bountyAmount":10000,"currency":"EGP","deadline":"2027-06-01T00:00:00Z","autoFundEscrow":True,"paymentMethod":"VodafoneCash"}, token=CT)
check("split-test problem auto-funded", s==200 and p100["escrowVerified"]==True, str(p100)[:120])
s,sa=call("POST",f"/api/problems/{p100['id']}/submissions",{"pitchText":"حل أحمد"}, token=DT)
s,sb=call("POST",f"/api/problems/{p100['id']}/submissions",{"pitchText":"حل سارة"}, token=ST)
s,_=call("PATCH",f"/api/submissions/{sa['id']}/shortlist", None, token=CT); check("shortlist A", s==200)
s,_=call("PATCH",f"/api/submissions/{sb['id']}/shortlist", None, token=CT); check("shortlist B", s==200)
s,exp2=call("POST",f"/api/problems/{p100['id']}/resolve-expired", {}, token=AT)
check("split math exact: fee=1500 perSolver=2125 refund=4250 solvers=2", s==200 and exp2["platformFee"]==1500 and exp2["paidPerSolver"]==2125 and exp2["refundedToCreator"]==4250 and exp2["solversPaid"]==2, str(exp2))
s,an2=call("GET","/api/admin/analytics", token=AT); check("analytics after fix", s==200 and an2["totalCommissions"]>=1500, str(an2)[:200])

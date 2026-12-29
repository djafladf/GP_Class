# GP_Class | 마법 시전과 차지 설계 인수인계

다른 PC에서 같은 Unity 프로젝트를 열고 이 문서를 기준으로 작업을 이어간다. 경로는 프로젝트 루트 기준이다. 아래의 **현재 구현**은 문서 작성 시점의 코드이고 **권장 변경**은 아직 적용하지 않은 초안이다. 마법 시스템의 동작과 코드 연결 범위만 다룬다.

## 2026-12-28 추가 작업 내역
- 콤보 판정 중 후속타를 막던 `HasPendingCast` 검사를 제거했다.(마법 시전중 다른 마법 시전 방지는 Player자체에서 이미 막혀있어(Scroll 불가) 과한 제약으로 판단.)
- `Catalyst.Exceed()`가 첫 타와 후속타를 구분하고 `AttackLevel`로 공격을 선택한다.
- `MagicScript.TryCast()`가 발사 시 ST·FP를 검사하고 성공 시 차감한다. 실패하면 공격 종료 시 `CastFail`로 전환한다.
- `Magic1`은 비락온 시 캐릭터 전방 기준 좌우 30° 이내에서 카메라의 상하 조준을 반영하고, 락온 시 타깃을 직접 조준한다.
- 현재 첫 타부터 `Use()`를 호출하는 테스트 상태다. 첫 타 연출과 후속 발사 분기를 복원해야 한다.
### 해야 할 것
- 현재 만든 Magic1을 1타를 마법진(마름모 모양) 형성, 2타 후 부터는 Ball 발사로
- Staff1의 차지시 효과 추가.
- 차지 마법 만들기. 차지 마법은 차지후 발사 종료(원기옥 같은?)와 차지 후 지속 발사 형태(빔 같은거)로 나뉜다. 지속 발사 형태시에 Lock이 아니면 Scroll이 가능해지며(대신 속도가 조금 느려짐(편의성)), Char Front로 나간다.
- Scroll에서 Magic List의 마지막에는 빈 거를 넣기(장착한 수 + 1이 들어가는 것. 빈 곳으로 Scroll시 소비품, 마법은 없는 걸로 왼, 오른손은 맨손으로.)
- 장비 System 추가

# 2026-12-28 작업 메모

- 기존 공격 Curve에 마법 시전을 연결했다. Catalyst가 첫 공격과 후속타를 구분하고 MagicScript가 시전 조건과 비용을 확인해 발사를 처리한다.
- 첫 공격은 모션부터 진행하고 시전 실패 시 공격 종료 지점에서 CastFail로 이어진다. BaseAttack 복귀 구간에 맞춰 CastFail의 척추와 양팔 움직임을 조정했다.
- Magic1과 MagicBall에 투사체 10개 풀링, 상단 부채꼴 생성, 충전 후 카메라·락온 방향 발사를 구현했다.
- 현재 AttackPrep은 테스트용으로 첫 타부터 Use()를 호출한다. 첫 타 뒷판 연출과 후속 발사 분기 복원, 명중 처리와 빗나간 탄 회수가 남았다.

아래는 초기 설계 초안이다. 차지 입력과 실패 처리 등은 실제 코드와 차이가 있다.

## 1. 기본 방향

기존 오른손 공격과 차지 입력을 재사용한다. 별도 ChargeManager나 마법 전용 CurveState를 추가하지 않는다. 첫 구현은 오른손 촉매의 단일 시전을 기준으로 한다. 연속 시전은 예약된 마법과 현재 발사 중인 마법을 분리한 뒤 확장한다.

| 입력 또는 상황 | 의도한 결과 |
|---|---|
| 공격 | 선택한 마법을 일반 시전한다. 이전 차지량은 0으로 초기화한다. |
| 차지 누름 | 차지 가능한 마법을 기억하고 시간을 측정한다. |
| 차지를 누른 채 공격 | 그 시점의 차지량을 확정하고 강화 시전한다. |
| 차지 키만 놓음 | 발사와 비용 차감 없이 취소한다. |
| 유효한 시전 시도에서 FP 부족, 미장착, 요구치 부족, 촉매 불일치 | 차지를 정리하고 CastFail을 한 번만 요청한다. |
| 피격, 조작 잠금, 공격 불가 구간의 입력 | 기존 입력 제한을 따른다. 실패 연출을 반복하지 않는다. |

## 2. 현재 구현과 연결 지점

| 파일 | 확인한 내용 |
|---|---|
| Assets/Scripts/Man/Player.cs | OnCharge, SmoothCharge, ChargeEnd, CanPayCurve, StartCurve, CheckEndCurve가 있다. ct는 자세 전환 가중치다. 현재 ct가 1일 때 Right.ChargeStart()를 부른다. |
| Assets/Scripts/Scriptable/Weapon/WeaponScript.cs | 일반 무기의 Exceed, AttackFail, ChargeStart/End, AttackPrep/End가 있다. |
| Assets/Scripts/Scriptable/Weapon/Catalyst.cs | 촉매가 chargingMagic과 castingMagic을 분리한다. Exceed 성공 시 차지량을 확정한다. AttackFail의 player.CastFail() 호출은 주석 상태다. |
| Assets/Scripts/Scriptable/Magic/Magic.cs | cDuration과 ac를 보관한다. cDuration이 0 이하이면 차지 불가다. |
| Assets/Scripts/Scriptable/Magic/MagicScript.cs | ChargeRatio, cPower, NormalCast, ChargeRelease, ChargeStart/End가 있다. 일반은 ac.One[0], 차지는 ac.Charging[1]을 선택한다. |
| Assets/Scripts/Scriptable/AttackClips.cs | AttackClip에 StUsement, FpUsement, CAWOF가 있다. 공통 CanPay는 엄격한 부등호를 사용하고 CAWOF 기본값은 true다. |
| Assets/Scripts/Man/DataManager.cs | Magic 목록을 제공한다. PlayerState.mi가 현재 선택 인덱스다. |

## 3. 권장 변경 순서

### A. 선택과 자원 검사

Catalyst.CurrentMagic은 음수 인덱스까지 걸러야 한다. 초기화 시 PlayerScript 참조가 아직 없는 경우도 확인한다.

~~~csharp
if (!player || !data || data.Magic == null) return null;
int i = player.GetState().mi;
return (uint)i < (uint)data.Magic.Count ? data.Magic[i] : null;
~~~

FP 부족 시 항상 실패하는 마법은 MagicScript의 CanPay에서 아래처럼 검사한다. 기존 일반 무기의 CAWOF 정책은 유지한다. 보유량이 비용과 정확히 같아도 성공하는 기준이다.

~~~csharp
protected virtual bool CanPay(AttackClip attack, PlayerState state)
{
    return state.ST >= attack.StUsement && state.FP >= attack.FpUsement;
}
~~~

요구 능력치와 촉매 호환 조건은 프로젝트의 장비 규칙이 정해지면 추가한다. 미장착은 MagicScript 자체가 없으므로 촉매에서 처리한다. 데이터 누락은 개발 로그에도 기록한다.

### B. 차지 시작과 취소

- OnCharge에서 입력 잠금, 중복 시작, Right.Info.AllowCH와 Catalyst.CanCharge()를 검사한다. 키 해제는 시작 조건과 별개로 처리한다.
- 현재는 자세 전환이 완료되기 전에 공격하면 chargingMagic이 비어 있을 수 있다. 촉매는 입력 승인 즉시 ChargeStart()를 한 번 호출한다. SmoothCharge의 기존 호출은 일반 무기에만 남겨 중복 시작과 타이머 재설정을 막는다.
- 차지 시작 시 기본 사용 가능 여부를 검사하고, 비용은 시전 확정 때 다시 검사한다. 사전 검사에 상태를 변경하는 Catalyst.Exceed()를 호출하지 않는다.
- 차지를 시작한 마법은 chargingMagic에 고정한다. 차지 중 마법 교체는 우선 제한하거나 교체 직전에 차지를 취소한다.
- 키 해제, 무기 교체, 양손 전환, 피격, 조작 잠금에서는 ChargeEnd()로 정리한다. 취소 경로에서는 ChargeRelease()를 호출하지 않는다.

### C. 공격 확정과 발사

~~~text
OnRHand → SetAnimCurve → StartCurve → CanPayCurve
  → Catalyst.Exceed → MagicScript.Exceed
  → 성공하면 castingMagic 고정
  → 차지 공격은 ChargeRelease(), 일반 공격은 NormalCast()
  → StartCurve에서 기존 차지를 종료하고 ST와 FP를 한 번 차감
  → AttackStart → Catalyst.AttackPrep → castingMagic.AttackPrep(0)
  → AttackEnd → castingMagic.AttackEnd(0) → 참조 해제
~~~

ChargeRelease()가 ChargeEnd()보다 먼저 실행되어야 한다. 현재 ChargeRatio는 charging이 false가 되면 0을 반환한다. 실제 발사 시에는 저장해 둔 cPower를 사용한다.

~~~csharp
// 개별 마법의 AttackPrep에서 사용할 예시. 최대 배율은 임시값이다.
float multiplier = Mathf.Lerp(1f, 1.5f, cPower);
~~~

Player.StartCurve의 기존 ST 차감은 유지한다. 선택한 AttackClip을 승인된 공격에 한해 전달하고, 촉매의 FP는 다음과 같이 처리한다. 실패하거나 취소한 공격의 비용이 다음 공격에 남지 않도록 한다.

~~~csharp
// attack은 이번에 승인된 AttackClip이다. 위에서 잔량 검사를 마친 경우에만 실행한다.
float costFP = attack.FpUsement;
if (costFP > 0f)
{
    ui.CharPoint(1, costFP);
    ps.FP -= costFP;
}
~~~

시전 확정 후 피격으로 발사가 중단되면 비용은 환불하지 않는 안이다. 발사 전 취소 시 castingMagic과 이펙트를 정리하고, 다음 공격에서 이전 마법이 나가지 않게 한다. 단발 마법은 중복 발사도 방지한다.

### D. 실패 처리와 콤보 주의점

현재 Catalyst.Exceed는 실패하면 null을 반환한다. Player.CanPayCurve도 null이면 바로 false를 반환한다. 따라서 Catalyst.AttackFail 내부의 주석만 풀어서는 실패 처리가 연결되지 않는다.

- 입력이 허용된 실제 시전 시도가 실패한 지점 한 곳에서만 Catalyst.AttackFail()을 호출한다. Player.CastFail()을 구현하고 연결한다.
- 실패 진입 시 진행 중인 차지와 가중치 트윈을 취소한다. 실패 중 중복 입력을 차단하고, 종료나 강제 중단 시 잠금과 Upper 가중치를 원복한다. 이동은 허용한다.
- CheckEndCurve는 콤보 후보를 여러 프레임 검사할 수 있다. 검사 때마다 FP를 차감하거나 실패를 재생하면 안 된다. 현재 Catalyst.Exceed는 성공 시 castingMagic과 cPower까지 바꾸므로 순수 검사 함수로 사용할 수 없다.
- 우선 촉매의 공격 예약을 막는다. 연속 시전을 추가할 때는 조건 검사와 확정 처리를 분리하고 예약 소비 시점에만 마법과 비용을 확정한다.

## 4. 다른 PC에서 확인할 항목

- [ ] 대상 PC의 Catalyst.cs와 MagicScript.cs가 위 버전인지 먼저 비교한다.
- [ ] 마법 목록이 비었거나 mi가 -1이어도 예외 없이 실패를 한 번만 처리한다.
- [ ] FP가 비용보다 1 부족하면 실패하고, 정확히 같으면 성공 후 0이 된다.
- [ ] 차지 직후 빠르게 공격해도 마법이 누락되지 않는다. 부분 차지와 최대 차지의 효과가 구분된다.
- [ ] 키 해제와 장비 교체로 취소하면 발사와 비용 차감이 없다.
- [ ] 차지 공격 직후 일반 공격의 cPower는 0이다.
- [ ] 시전 중 선택 마법이 바뀌어도 최초 확정한 마법만 발사된다.
- [ ] 피격으로 중단한 뒤 입력 잠금, 이펙트, 이전 발사 정보가 남지 않는다.
- [ ] 일반 무기 공격, 차지, 콤보와 ST 차감은 종전대로 동작한다.

# 나의 신부 \~당신만의 새 신부\~ 한글 패치

## 개요

XBOX 360 독점 게임인 `나의 신부 ~당신만의 새 신부~`의 한글패치를 제공하는 프로그램입니다.

## 샘플 이미지
<p align="center">
  <img src="samples/sample1.jpg" width="49%">
  <img src="samples/sample2.jpg" width="49%"><br>
  <img src="samples/sample3.jpg" width="49%">
  <img src="samples/sample4.jpg" width="49%">
</p>

## 지원되는 기능
* 일본어 텍스트 및 일본어 이미지 한글로 교체
* DLC 번역
* 이름 입력 시 한국어 키보드 지원
* 치트 옵션 제공
  * 인트로 스킵
  * 개발자 모드 활성화

## 패치 방법
* 프로그램을 실행시킵니다.
* 원본 게임을 드래그 & 드롭 합니다. (클릭해서 파일을 고를 수도 있습니다)
  * ISO 파일, XEX 폴더(`default.xex`가 들어 있는 폴더), GOD 폴더를 지원합니다.
  * DLC를 보유한 경우 DLC가 들어 있는 폴더도 드래그 & 드롭 합니다.
* 출력 형식(ISO / GOD / XEX)을 선택합니다. 여러 개를 함께 선택할 수 있습니다.
* [한글 패치] 버튼을 눌러 패치를 진행 합니다.
* 결과물은 원본과 같은 경로에 저장됩니다.
  * ISO: `_repacked` 이름이 추가된 iso 파일
  * GOD: `_GOD` 이름이 추가된 폴더
  * XEX: `_XEX` 이름이 추가된 폴더
  * DLC: `_repacked` 이름이 추가된 폴더 (안의 폴더 구조는 원본과 같습니다)
  * 개발자 모드를 선택하면 이름 뒤에 `_debug`가 추가됩니다.

## 요구사항
* Windows 10 이상
* 정품 게임 (ISO / XEX 폴더 / GOD)

## 다운로드
**[릴리즈 페이지](../../releases)** 에서 다운로드하세요.

본 패치를 다운로드하거나 사용하는 경우 아래의 면책조항 및 이용안내를 확인하고 이에 동의한 것으로 간주합니다.

## 면책조항

본 프로젝트는 비영리 목적의 팬 번역 프로젝트이며, 원작의 저작권은 해당 권리자에게 있습니다.

본 프로젝트는 게임 데이터, 실행 파일 또는 기타 저작권이 있는 원본 데이터를 포함하거나 배포하지 않습니다.

패치를 사용하려면 사용자가 합법적으로 취득한 원본 게임이 필요합니다.

프로젝트 운영자는 본 패치의 사용으로 인해 발생하는 어떠한 손해나 문제에 대해서도 책임을 지지 않습니다.

권리자의 요청이 있을 경우 본 프로젝트는 관련 자료의 공개를 중단하거나 삭제하는 등 필요한 조치를 취할 수 있습니다.

## 라이선스

이 프로젝트는 MIT License를 따릅니다. 자세한 내용은 LICENSE 파일을 참고해 주세요.

Copyright (c) 2026 Gideon

### Fonts

이 프로젝트는 경기천년체 폰트를 사용하고 있습니다.

© GYEONGGI PROVINCE. All Rights Reserved.

### Third-Party Software

| 구성요소 | 용도 | 라이선스 |
|---|---|---|
| [extract-xiso](https://github.com/XboxDev/extract-xiso) | ISO 해제·재생성 | BSD License |
| [iso2god-rs](https://github.com/iliazeus/iso2god-rs) | GOD 변환 | MIT License |
| XexTool v6.3 | XEX 처리 | xorloser |

This product includes software developed by in <in@fishtank.com>.

자세한 내용은 `docs/THIRD_PARTY_NOTICES.txt` 파일을 참고해 주세요.

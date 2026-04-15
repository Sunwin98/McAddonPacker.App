# MCAddon Packer

เครื่องมือสำหรับรวมโฟลเดอร์ Minecraft Bedrock Behavior Pack และ Resource Pack ให้เป็นไฟล์ `.mcaddon` บน Windows และสามารถติดตั้งเมนูคลิกขวาใน Explorer เพื่อแพ็กไฟล์ได้ทันที

## ความสามารถหลัก

- ตรวจจับ `manifest.json` เพื่อแยกว่าเป็น Behavior Pack หรือ Resource Pack
- เลือกได้ทั้งโฟลเดอร์ BP/RP โดยตรง หรือเลือกโฟลเดอร์แม่ที่มี BP/RP อยู่ภายใน
- รองรับการเรียกจาก Windows Explorer context menu
- รวมหลายโฟลเดอร์เป็น `.mcaddon` เดียว
- สร้างไฟล์ชื่อซ้ำแบบเพิ่ม `(1)`, `(2)` อัตโนมัติ

## ความต้องการระบบ

- Windows 10 หรือ Windows 11
- .NET SDK 9.0 สำหรับการ build จาก source
- Inno Setup ถ้าต้องการสร้างไฟล์ installer

## โครงสร้างโปรเจกต์

- `src/McAddonPacker.Core` ตรรกะอ่าน manifest, ตรวจจับ pack และสร้าง `.mcaddon`
- `src/McAddonPacker.App` แอป WPF สำหรับใช้งานตรงและรองรับการถูกเรียกจาก context menu
- `installer/setup.iss` สคริปต์ Inno Setup สำหรับติดตั้งโปรแกรมและเพิ่มเมนูคลิกขวา

## วิธี build

```powershell
dotnet build McAddonPacker.sln
```

## วิธี publish เป็นไฟล์พร้อมติดตั้ง

```powershell
dotnet publish src/McAddonPacker.App/McAddonPacker.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

ไฟล์ที่ได้จะอยู่ที่:

```text
src/McAddonPacker.App/bin/Release/net9.0-windows/win-x64/publish/
```

## วิธีสร้าง installer

1. ติดตั้ง Inno Setup
2. เปิดไฟล์ `installer/setup.iss`
3. กด Build ใน Inno Setup Compiler
4. จะได้ไฟล์ setup สำหรับติดตั้งโปรแกรมลงเครื่อง

เมื่อติดตั้งแล้ว โปรแกรมจะเพิ่มเมนู `Pack as .mcaddon` ใน Explorer สำหรับโฟลเดอร์

## วิธีใช้งาน

### แบบที่ 1: เปิดแอปโดยตรง

1. เปิด `McAddonPacker.exe`
2. กด `Add Folder`
3. เลือกโฟลเดอร์ BP, RP หรือโฟลเดอร์แม่ที่มี BP/RP อยู่ข้างใน
4. โปรแกรมจะ preview รายการ pack ที่ตรวจพบ
5. กด `Pack .mcaddon`
6. ไฟล์ `.mcaddon` จะถูกสร้างในตำแหน่งที่โปรแกรมคำนวณให้ตามโฟลเดอร์ที่เลือก

### แบบที่ 2: ใช้จากคลิกขวาใน Explorer

1. ติดตั้งโปรแกรมผ่าน setup
2. คลิกขวาที่โฟลเดอร์ BP, RP หรือโฟลเดอร์แม่
3. เลือก `Pack as .mcaddon`
4. โปรแกรมจะเปิดขึ้นและเริ่มรวมไฟล์ให้โดยอัตโนมัติ

### แบบที่ 3: เลือกหลายโฟลเดอร์พร้อมกัน

1. เลือกหลายโฟลเดอร์ใน Explorer
2. คลิกขวาแล้วเลือก `Pack as .mcaddon`
3. โปรแกรมจะรวม path จากหลาย instance แล้วสร้าง `.mcaddon` เดียว

## กติกาการตรวจจับแพ็ก

- ถ้า `manifest.json` มี module type เป็น `data` จะถือว่าเป็น Behavior Pack
- ถ้า `manifest.json` มี module type เป็น `resources` จะถือว่าเป็น Resource Pack
- ถ้าโฟลเดอร์ที่เลือกไม่มี `manifest.json` ตรงระดับบนสุด โปรแกรมจะค้นหาโฟลเดอร์ย่อยต่อ

## ตำแหน่งไฟล์ผลลัพธ์

- ถ้าเลือกโฟลเดอร์ pack โดยตรง ไฟล์ `.mcaddon` จะถูกสร้างในโฟลเดอร์แม่
- ถ้าเลือกโฟลเดอร์แม่ที่มีหลาย pack อยู่ข้างใน ไฟล์ `.mcaddon` จะถูกสร้างในโฟลเดอร์นั้น
- ถ้าเลือกหลายโฟลเดอร์จากตำแหน่งเดียวกัน ไฟล์ `.mcaddon` จะถูกสร้างในโฟลเดอร์แม่ร่วม

## หมายเหตุ

- `.mcaddon` เป็น ZIP archive มาตรฐานที่ภายในมีโฟลเดอร์ของ pack อยู่ครบ
- โปรแกรมนี้ไม่แก้ไขไฟล์ต้นฉบับ และจะสร้าง archive ใหม่เท่านั้น
- ถ้าคลิกขวาแล้วไม่เห็นเมนูบน Windows 11 ให้ลอง `Shift + Right Click` เพื่อเปิด classic context menu
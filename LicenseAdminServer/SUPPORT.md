# Qo'llab-quvvatlash

- Murojaatlar `/admin/support` sahifasida ko'riladi. Yopilgan murojaatlar yetti kundan keyin yozishma va rasmlari bilan avtomatik o'chiriladi; ochiq murojaatlar o'chirilmaydi.
- Har bir rasm 15 MiB (15 728 640 bayt) dan katta bo'lmasligi kerak. PNG, JPEG va WebP qabul qilinadi. Server katta xotira sarfini cheklash uchun 40 million pikseldan katta va ko'p kadrli rasmlarni qabul qilmaydi.
- Mijoz administratoriga murojaatni yopish va qayta ochish uchun alohida tasdiqlash paroli kerak. Uni bosh administrator murojaat sahifasida o'rnatadi va mijozga xavfsiz yo'l bilan yetkazadi. Parol litsenziyadagi barcha murojaatlar uchun amal qiladi. Besh marta noto'g'ri kiritilsa, urinishlar 15 daqiqaga cheklanadi.
- Qo'llab-quvvatlash ma'lumotlari va parollari faqat HTTPS orqali uzatiladi. HTTPS serverning o'zida tugatilsa, qo'shimcha sozlama shart emas. Agar HTTPS ishonchli vositachida tugatilsa, `SUPPORT_TRUSTED_PROXY_NETWORKS` o'zgaruvchisiga **faqat shu boshqariladigan vositachilar** manzillarini CIDR formatida, vergul bilan ajratib kiriting. Masalan, vositachi haqiqatan ham mahalliy manzilda bo'lsa: `SUPPORT_TRUSTED_PROXY_NETWORKS=127.0.0.1/32,::1/128`. Bu misol har bir xostingga mos kelmaydi.
- Server faqat ko'rsatilgan vositachidan kelgan `X-Forwarded-Proto: https` qiymatiga ishonadi. Vositachi tashqi mijoz yuborgan shu sarlavhani olib tashlab, o'zining to'g'ri qiymatini qo'yishi kerak. Noma'lum, umumiy yoki mijozlar kira oladigan tarmoqni ishonchli deb belgilamang. Sozlama bo'lmasa, vositachi ortidagi qo'llab-quvvatlash so'rovlari rad etiladi.
- Render Free web xizmati uchun `SUPPORT_RENDER_FREE_PUBLIC_ONLY=true` alohida tartib mavjud. Bu faqat Render ommaviy ulanishlarni HTTPS ga yo'naltirishi va Free web xizmatlari xususiy tarmoqdan kiruvchi so'rovlarni qabul qilmasligi kafolatlariga asoslanadi: [web xizmatlar](https://render.com/docs/web-services), [xususiy tarmoq](https://render.com/docs/private-network). Faqat mahalliy vositachidan kelgan HTTPS sarlavhasi qabul qilinadi. Server `RENDER=true`, `RENDER_SERVICE_TYPE=web` va mazkur xizmatda kuzatilgan `RENDER_CPU_COUNT=0.15` ni talab qiladi; boshqacha bo'lsa bu tartib rad etiladi va xato server jurnaliga yoziladi. Tarif yoki tarmoq sharoitlari o'zgartirilishidan oldin bu sozlamani olib tashlang va ishonchli vositachini sozlang. Render Free ishchi muhit uchun tavsiya etilmaydi.

Rasm formatlari va hajm chegarasini tekshirish:

```bash
dotnet run --project SupportTests/SupportTests.csproj
```

PostgreSQL sinovlari uchun `SUPPORT_TEST_DATABASE` ga alohida sinov bazasi ulanish satrini bering. Sinov noyob vaqtinchalik sxema yaratadi va yakunda uni o'chiradi; ishchi ma'lumotlar bazasidan foydalanmang.

// Hàm hiển thị tin nhắn của bot (Đã sửa)
function displayBotMessage(messageText) {
    const chatBody = document.querySelector('.chat-body');
    const messageElement = document.createElement('div');
    messageElement.classList.add('bot-message');

    // ▼▼▼ ĐÃ SỬA CHỖ NÀY ▼▼▼
    // 1. Dùng hàm marked.parse() để dịch Markdown sang HTML
    const htmlMessage = marked.parse(messageText);

    // 2. Dùng .innerHTML để trình duyệt hiển thị HTML
    // Nó sẽ hiển thị link: "<a href='/Shop/Detail/123'>Áo Sơ Mi</a>..."
    messageElement.innerHTML = htmlMessage;
    // ▲▲▲ KẾT THÚC SỬA ▲▲▲

    chatBody.appendChild(messageElement);
}
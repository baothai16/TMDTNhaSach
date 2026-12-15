// =====================================================================
// TÌM KIẾM TRỰC TIẾP (AJAX)
// Gõ vào ô tìm kiếm -> onkeyup gọi showResult(str, boxId)
// -> XMLHttpRequest gửi GET /SanPham/GoiY?q=... (máy chủ C# truy vấn SQL Server)
// -> nhận đoạn HTML gợi ý và đưa vào khung kết quả.
// Có trạng thái: đang tìm, không có kết quả (do máy chủ trả về), lỗi kết nối.
// =====================================================================
var liveTimer = null;
var liveRequest = null;

function showResult(str, boxId)
{
    var box = document.getElementById(boxId || "livesearch");
    if (!box)
    {
        return;
    }

    var input = box.parentElement.querySelector("input");
    if (str.trim().length === 0)
    {
        hideBox(box, input);
        return;
    }

    clearTimeout(liveTimer);
    // Chờ người dùng ngừng gõ 200ms rồi mới gửi yêu cầu
    liveTimer = setTimeout(function ()
    {
        if (liveRequest)
        {
            liveRequest.abort();
        }

        box.innerHTML = '<div class="ls-state" role="status">Đang tìm…</div>';
        openBox(box, input);

        var xmlhttp = new XMLHttpRequest();
        liveRequest = xmlhttp;
        xmlhttp.onreadystatechange = function ()
        {
            if (this.readyState !== 4)
            {
                return;
            }
            if (this.status === 200)
            {
                box.innerHTML = this.responseText;
            }
            else if (this.status !== 0)
            {
                box.innerHTML = '<div class="ls-state error" role="alert">Không tải được gợi ý. Thử lại sau.</div>';
            }
        };
        xmlhttp.onerror = function ()
        {
            box.innerHTML = '<div class="ls-state error" role="alert">Mất kết nối tới máy chủ.</div>';
        };
        var admin = box.dataset.admin === "true" ? "&admin=true" : "";
        xmlhttp.open("GET", "/SanPham/GoiY?q=" + encodeURIComponent(str) + admin, true);
        xmlhttp.send();
    }, 200);
}

function openBox(box, input)
{
    box.style.display = "block";
    if (input)
    {
        input.setAttribute("aria-expanded", "true");
    }
}

function hideBox(box, input)
{
    box.innerHTML = "";
    box.style.display = "none";
    if (input)
    {
        input.setAttribute("aria-expanded", "false");
    }
}

// Đóng khung gợi ý khi bấm ra ngoài
document.addEventListener("click", function (e)
{
    document.querySelectorAll(".livesearch-box").forEach(function (box)
    {
        if (!box.parentElement.contains(e.target))
        {
            hideBox(box, box.parentElement.querySelector("input"));
        }
    });
});

// Bàn phím: Esc đóng gợi ý, mũi tên xuống chuyển vào danh sách gợi ý
document.addEventListener("keydown", function (e)
{
    var input = e.target.closest ? e.target.closest(".search-box input") : null;
    var item = e.target.closest ? e.target.closest(".ls-item") : null;
    var box = (input || item) ? (input || item).closest(".search-box").querySelector(".livesearch-box") : null;
    if (!box)
    {
        return;
    }

    if (e.key === "Escape")
    {
        hideBox(box, box.parentElement.querySelector("input"));
        box.parentElement.querySelector("input").focus();
    }
    else if (e.key === "ArrowDown")
    {
        var next = item ? item.nextElementSibling : box.querySelector(".ls-item");
        if (next && next.classList.contains("ls-item"))
        {
            e.preventDefault();
            next.focus();
        }
    }
    else if (e.key === "ArrowUp" && item)
    {
        e.preventDefault();
        var prev = item.previousElementSibling;
        if (prev)
        {
            prev.focus();
        }
        else
        {
            box.parentElement.querySelector("input").focus();
        }
    }
});

// =====================================================================
// Tiện ích giao diện
// =====================================================================

// Form có data-confirm: hỏi lại trước khi gửi (xóa, hủy đơn...)
// Mọi form POST: khóa nút gửi để tránh bấm 2 lần, hiện trạng thái đang xử lý
document.addEventListener("submit", function (e)
{
    var form = e.target;
    var msg = form.getAttribute("data-confirm");
    if (msg && !window.confirm(msg))
    {
        e.preventDefault();
        return;
    }
    if (form.method.toLowerCase() !== "post" || e.defaultPrevented)
    {
        return;
    }

    var button = e.submitter;
    // Đợi trình duyệt lấy giá trị form xong rồi mới khóa nút (nút có name/value vẫn được gửi)
    setTimeout(function ()
    {
        form.querySelectorAll("button[type=submit], button:not([type])").forEach(function (b)
        {
            b.disabled = true;
        });
        if (button && button.dataset.busyText)
        {
            button.setAttribute("aria-busy", "true");
            button.lastChild.textContent = " " + button.dataset.busyText;
        }
    }, 0);
});

// Khôi phục nút khi người dùng quay lại trang bằng nút Back
window.addEventListener("pageshow", function (e)
{
    if (!e.persisted)
    {
        return;
    }
    document.querySelectorAll("form button[disabled]").forEach(function (b)
    {
        b.disabled = false;
        b.removeAttribute("aria-busy");
    });
});

// Mở/đóng menu trái trên màn hình nhỏ
document.addEventListener("click", function (e)
{
    var toggle = e.target.closest("[data-toggle-sidebar]");
    var sidebar = document.querySelector(".sidebar");
    if (!sidebar)
    {
        return;
    }
    if (toggle)
    {
        var open = sidebar.classList.toggle("open");
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
    }
    else if (sidebar.classList.contains("open") && !sidebar.contains(e.target))
    {
        sidebar.classList.remove("open");
    }
});

// Xem trước ảnh khi chọn file
document.addEventListener("change", function (e)
{
    if (e.target.matches("input[type=file][data-preview]"))
    {
        var img = document.getElementById(e.target.dataset.preview);
        var file = e.target.files[0];
        if (img && file)
        {
            img.src = URL.createObjectURL(file);
            img.classList.remove("d-none");
        }
    }
});

(function () {
  'use strict';

  const get = (selector) => document.querySelector(selector);
  const getAll = (selector) => Array.from(document.querySelectorAll(selector));

  function initAOS() {
    if (window.AOS && typeof window.AOS.init === 'function') {
      window.AOS.init({
        duration: 1000,
        once: true,
        easing: 'ease-out-cubic'
      });
    }
  }

  function initNavbar() {
    const nav = get('.navbar-premium');

    if (!nav) {
      return;
    }

    const update = () => {
      nav.style.background =
        window.scrollY > 50
          ? 'rgba(0,0,0,0.98)'
          : 'rgba(0,0,0,0.95)';
    };

    update();

    window.addEventListener('scroll', update, {
      passive: true
    });
  }

  function showToast(message) {
    let toast = get('#cartToast');

    if (!toast) {
      toast = document.createElement('div');
      toast.id = 'cartToast';
      toast.className = 'cart-toast';
      document.body.appendChild(toast);
    }

    toast.textContent = message;
    toast.classList.add('show');

    window.clearTimeout(showToast.timer);

    showToast.timer = window.setTimeout(() => {
      toast.classList.remove('show');
    }, 2200);
  }

  function initRealCartLinks() {
    getAll('.add-to-cart-btn').forEach((button) => {
      button.addEventListener('click', () => {
        showToast('Vehicle added to cart');
      });
    });
  }

  function initContactForm() {
    const form = get('#contactForm');

    if (!form) {
      return;
    }

    form.addEventListener('submit', (event) => {
      event.preventDefault();

      let message = form.querySelector('.form-message');

      if (!message) {
        message = document.createElement('div');
        message.className = 'form-message';
        form.appendChild(message);
      }

      message.textContent =
        'Thank you. Your message has been received and our showroom team will contact you soon.';

      form.reset();
    });
  }

  function initCountdown() {
    const daysNode = get('#days');
    const hoursNode = get('#hours');
    const minutesNode = get('#minutes');
    const secondsNode = get('#seconds');

    if (!daysNode || !hoursNode || !minutesNode || !secondsNode) {
      return;
    }

    const deadline = new Date();
    deadline.setDate(deadline.getDate() + 7);

    const tick = () => {
      const diff = Math.max(0, deadline.getTime() - Date.now());

      daysNode.textContent = String(Math.floor(diff / 86400000)).padStart(2, '0');
      hoursNode.textContent = String(Math.floor((diff / 3600000) % 24)).padStart(2, '0');
      minutesNode.textContent = String(Math.floor((diff / 60000) % 60)).padStart(2, '0');
      secondsNode.textContent = String(Math.floor((diff / 1000) % 60)).padStart(2, '0');
    };

    tick();
    window.setInterval(tick, 1000);
  }

  function initWishlist() {
    getAll('.wishlist-btn').forEach((button) => {
      button.addEventListener('click', (event) => {
        event.preventDefault();
        showToast('Wishlist saved for your next showroom visit');
      });
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    initAOS();
    initNavbar();
    initRealCartLinks();
    initContactForm();
    initCountdown();
    initWishlist();
  });
}());
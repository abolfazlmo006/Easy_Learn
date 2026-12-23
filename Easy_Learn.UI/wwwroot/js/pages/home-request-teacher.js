
        function goToStep(step) {
            // Update step indicators
            document.querySelectorAll('.tr-step').forEach(function (el) {
                var s = parseInt(el.getAttribute('data-step'));
                el.classList.remove('tr-step--active', 'tr-step--done');
                if (s < step) el.classList.add('tr-step--done');
                if (s === step) el.classList.add('tr-step--active');
            });

            // Update step line
            var stepLine = document.querySelector('.tr-step-line');
            if (step > 1 && stepLine) {
                stepLine.classList.add('tr-step-line--done');
            } else if (stepLine) {
                stepLine.classList.remove('tr-step-line--done');
            }

            // Update step content
            document.querySelectorAll('.tr-form-step').forEach(function (el) {
                el.classList.remove('tr-form-step--active');
            });
            document.getElementById('step' + step).classList.add('tr-form-step--active');

            // Smooth scroll to form header
            document.querySelector('.tr-form-header').scrollIntoView({ behavior: 'smooth', block: 'start' });
        }

        function getPersianValidationMessage(input) {
            var v = input.validity;
            if (v.valueMissing) return 'لطفاً این فیلد را تکمیل کنید.';
            if (v.typeMismatch) {
                if (input.type === 'email') return 'لطفاً یک ایمیل معتبر وارد کنید.';
                if (input.type === 'url') return 'لطفاً یک نشانی اینترنتی معتبر (با https://) وارد کنید.';
                return 'مقدار واردشده معتبر نیست.';
            }
            return 'مقدار واردشده معتبر نیست.';
        }

        function showFieldError(input, message) {
            var group = input.closest('.tr-form-group');
            if (!group) return;
            var errEl = group.querySelector('.tr-form-error');
            if (errEl) errEl.textContent = message || '';
        }

        function validateStep(stepEl) {
            var inputs = stepEl.querySelectorAll('.tr-form-control[required]');
            var allValid = true;
            var firstInvalid = null;

            inputs.forEach(function (input) {
                if (!input.checkValidity()) {
                    allValid = false;
                    if (!firstInvalid) firstInvalid = input;
                    showFieldError(input, getPersianValidationMessage(input));
                } else {
                    showFieldError(input, '');
                }
            });

            if (firstInvalid) firstInvalid.focus();
            return allValid;
        }

        function validateAndGoToStep(step) {
            var step1 = document.getElementById('step1');
            if (validateStep(step1)) {
                goToStep(step);
            }
        }

        var teacherForm = document.getElementById('teacherForm');
        if (teacherForm) {
            teacherForm.addEventListener('submit', function (e) {
                var step2 = document.getElementById('step2');
                if (step2 && !validateStep(step2)) {
                    e.preventDefault();
                }
            });
        }

        // Add focus ring animation to inputs
        document.querySelectorAll('.tr-form-control').forEach(function (input) {
            input.addEventListener('focus', function () {
                this.closest('.tr-input-wrapper').classList.add('tr-input-wrapper--focused');
            });
            input.addEventListener('blur', function () {
                this.closest('.tr-input-wrapper').classList.remove('tr-input-wrapper--focused');
            });
        });
    
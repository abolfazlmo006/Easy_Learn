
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

        function validateAndGoToStep(step) {
            var form = document.getElementById('teacherForm');
            var step1 = document.getElementById('step1');
            var inputs = step1.querySelectorAll('.tr-form-control[required]');
            var allValid = true;

            inputs.forEach(function (input) {
                if (!input.checkValidity()) {
                    allValid = false;
                    input.reportValidity();
                }
            });

            if (allValid) {
                goToStep(step);
            }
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
    
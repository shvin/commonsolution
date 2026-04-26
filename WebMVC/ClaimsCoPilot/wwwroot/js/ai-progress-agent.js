class AIProgressAgent {
    constructor($container, stepsConfig, options = {}) {
        this.$container = $container;
        this.stepsConfig = stepsConfig;
        this.options = Object.assign({
            successDelay: 1000,
            failDelay: 2000,
            agentLabel: "✨ AI Agent"   // 👈 default label
        }, options);
    }

    static getIcon(status) {
        switch (status) {
            case "not-started": return "<i class='far fa-circle text-muted'></i>";
            case "in-progress": return "<i class='fas fa-hourglass-half text-primary'></i>";
            case "success":     return "<i class='fas fa-check-circle text-success'></i>";
            case "fail":        return "<i class='fas fa-times-circle text-danger'></i>";
            default:            return "<i class='far fa-circle text-muted'></i>";
        }
    }

    showSpinner() {
        let stepsHtml = this.stepsConfig.map(step => `
            <div class="agent-step not-started" data-step="${step.id}">
              ${AIProgressAgent.getIcon("not-started")} ${step.label}
            </div>`).join("");

        let $spinner = $(`
          <div class="spinner-overlay">
            <div class="spinner-header">
              <div class="spinner-border text-primary" role="status" style="width:1.5rem;height:1.5rem;">
                <span class="sr-only">Loading...</span>
              </div>
              <div class="spinner-agent">${this.options.agentLabel}</div>
            </div>
            <div class="agent-steps">${stepsHtml}</div>
          </div>
        `);

        this.$container.append($spinner);
        this.$container.data("spinner", $spinner);
        this.$container.addClass("faded");
    }

    hideSpinner() {
        let $spinner = this.$container.data("spinner");
        if ($spinner) {
            $spinner.fadeOut(300, function () { $(this).remove(); });
            this.$container.removeData("spinner");
        }
        this.$container.removeClass("faded");
    }

    updateStep(stepId, status) {
        let $spinner = this.$container.data("spinner");
        if (!$spinner) return;

        let $step = $spinner.find(`[data-step='${stepId}']`);
        if ($step.length) {
            $step.removeClass("not-started in-progress success fail")
                 .addClass(status)
                 .html(`${AIProgressAgent.getIcon(status)} ${$step.text().trim()}`);
        }
    }

    finalize(status) {
        let $spinner = this.$container.data("spinner");
        if (!$spinner) return;

        const icons = {
            success: "<i class='fas fa-check-circle text-success' style='font-size:1rem;'></i>",
            fail:    "<i class='fas fa-times-circle text-danger' style='font-size:1rem;'></i>"
        };

        $spinner.find(".spinner-header").html(`
            ${icons[status]}
            <div class="spinner-agent ml-2">${this.options.agentLabel}</div>
        `);

        setTimeout(() => this.hideSpinner(), this.options[status + "Delay"]);
    }

    async run(apiFn) {
        this.showSpinner();

        for (let step of this.stepsConfig) {
            this.updateStep(step.id, "in-progress");
            try {
                await apiFn(step);
                this.updateStep(step.id, "success");
            } catch (err) {
                this.updateStep(step.id, "fail");
                this.finalize("fail");
                throw err;
            }
        }

        this.finalize("success");
    }
}

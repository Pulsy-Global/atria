import { CommonModule } from '@angular/common';
import {
    Component,
    EventEmitter,
    Input,
    OnChanges,
    OnDestroy,
    OnInit,
    Output,
    SimpleChanges,
    ViewEncapsulation,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { FuseConfigService } from 'fuse/services/config';
import { MonacoEditorModule } from 'ngx-monaco-editor-v2';
import { Subject, takeUntil } from 'rxjs';

@Component({
    selector: 'code-editor-tab',
    standalone: true,
    templateUrl: './code-editor-tab.component.html',
    encapsulation: ViewEncapsulation.None,
    imports: [
        CommonModule,
        FormsModule,
        MatButtonModule,
        MatIconModule,
        MatTooltipModule,
        MonacoEditorModule,
    ],
})
export class CodeEditorTabComponent implements OnInit, OnChanges, OnDestroy {
    @Input() title: string = '';
    @Input() description: string = '';
    @Input() templates: Record<string, string> = {};
    @Input() initialCode: string = '';
    @Input() dataType?: string | null = null;
    @Input() readOnly: boolean = false;

    @Output() codeChanged = new EventEmitter<string>();

    private _unsubscribeAll: Subject<void> = new Subject<void>();
    private _codeIsTouched = false;

    editorOptions = {
        theme: 'vs-dark',
        language: 'javascript',
        automaticLayout: true,
        minimap: { enabled: false },
        fontSize: 14,
        lineNumbers: 'on',
        scrollBeyondLastLine: false,
        wordWrap: 'on',
        readOnly: false,
        scrollbar: { useShadows: false, verticalScrollbarSize: 8, horizontalScrollbarSize: 8, alwaysConsumeMouseWheel: false },
    };

    code: string = '';

    constructor(private _fuseConfigService: FuseConfigService) {}

    ngOnInit(): void {
        this._fuseConfigService.config$
            .pipe(takeUntil(this._unsubscribeAll))
            .subscribe((config) => {
                let scheme = config.scheme;

                if (scheme === 'auto') {
                    scheme = this._getSystemScheme();
                }

                const newTheme = scheme === 'dark' ? 'vs-dark' : 'vs';
                if (this.editorOptions.theme !== newTheme) {
                    this.editorOptions = {
                        ...this.editorOptions,
                        theme: newTheme,
                    };
                }
            });

        this._codeIsTouched = !!this.initialCode;

        if (this.initialCode) {
            this.code = this.initialCode;
        } else if (this.readOnly) {
            this.code = '';
        } else {
            this.code = this._templateForDataType();

            if (this.code) {
                queueMicrotask(() => this.codeChanged.emit(this.code));
            }
        }
    }

    ngOnChanges(changes: SimpleChanges): void {
        if (changes['readOnly']) {
            this.editorOptions = {
                ...this.editorOptions,
                readOnly: this.readOnly,
            };
        }

        if (changes['initialCode'] && !changes['initialCode'].firstChange) {
            const newCode = changes['initialCode'].currentValue;
            if (newCode && newCode !== this.code) {
                this._codeIsTouched = true;
                this.code = newCode;
            }
        }

        if (changes['dataType'] && !changes['dataType'].firstChange) {
            this._reloadTemplateIfUntouched();
        }
    }

    ngOnDestroy(): void {
        this._unsubscribeAll.next();
        this._unsubscribeAll.complete();
    }

    private _getSystemScheme(): 'light' | 'dark' {
        if (window.matchMedia('(prefers-color-scheme: dark)').matches) {
            return 'dark';
        }
        return 'light';
    }

    private _templateForDataType(): string {
        return this.dataType ? this.templates[this.dataType] || '' : '';
    }

    private _reloadTemplateIfUntouched(): void {
        if (this.readOnly || this._codeIsTouched) {
            return;
        }

        const template = this._templateForDataType();

        if (template === this.code) {
            return;
        }

        this.code = template;
        this.codeChanged.emit(template);
    }

    onCodeChange(code: string): void {
        this._codeIsTouched = true;
        this.code = code;
        if (!this.readOnly) {
            this.codeChanged.emit(code);
        }
    }

    onFileUpload(event: Event): void {
        const input = event.target as HTMLInputElement;
        if (input.files && input.files.length > 0) {
            const file = input.files[0];
            const reader = new FileReader();

            reader.onload = (e) => {
                const content = e.target?.result as string;
                this.code = content;
                this.codeChanged.emit(content);
            };

            reader.readAsText(file);
            input.value = '';
        }
    }
}

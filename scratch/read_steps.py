import json

with open(r'C:\Users\Admin\.gemini\antigravity\brain\ff4dccac-0511-44b8-bf2e-c70f0bbeec71\.system_generated\logs\transcript.jsonl', 'r', encoding='utf-8') as f:
    for line in f:
        data = json.loads(line)
        idx = data.get('step_index')
        if idx is not None and 4450 <= idx <= 4530:
            print(f"STEP {idx} [{data.get('type')}]")
            if 'content' in data and data['content']:
                print(data['content'][:250].replace('\n', ' '))

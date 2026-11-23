import math, re, numpy as np

def quat_mult(q1, q2):
    x1, y1, z1, w1 = q1
    x2, y2, z2, w2 = q2
    return (
        w1*x2 + x1*w2 + y1*z2 - z1*y2,
        w1*y2 - x1*z2 + y1*w2 + z1*x2,
        w1*z2 + x1*y2 - y1*x2 + z1*w2,
        w1*w2 - x1*x2 - y1*y2 - z1*z2
    )

def decompose_yaw(q):
    x, y, z, w = q
    norm_y = math.sqrt(y*y + w*w)
    if norm_y > 1e-6:
        q_yaw = (0.0, y / norm_y, 0.0, w / norm_y)
    else:
        q_yaw = (0.0, 0.0, 0.0, 1.0)
    qy_inv = (0.0, -q_yaw[1], 0.0, q_yaw[3])
    q_swing = quat_mult(q, qy_inv)
    return q_yaw, q_swing

def parse_anim_full(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    
    # Split header from curves
    # Header ends right before '  m_FloatCurves:'
    idx_float = content.find('  m_FloatCurves:')
    if idx_float == -1:
        raise ValueError("Could not find m_FloatCurves in " + filepath)
    
    header = content[:idx_float + len('  m_FloatCurves:\n')]
    rest = content[idx_float + len('  m_FloatCurves:\n'):]
    
    # Split curve blocks by '  - serializedVersion: 2\n    curve:\n'
    raw_blocks = rest.split('  - serializedVersion: 2\n    curve:\n')
    
    # raw_blocks[0] is empty or whitespace before first curve
    curves = []
    # Find footer (m_PPtrCurves onwards) in the last block
    last_block = raw_blocks[-1]
    idx_footer = last_block.find('  m_PPtrCurves:')
    if idx_footer == -1:
        raise ValueError("Could not find m_PPtrCurves in last block")
    
    footer = last_block[idx_footer:]
    raw_blocks[-1] = last_block[:idx_footer]
    
    for b in raw_blocks:
        if not b.strip(): continue
        m_attr = re.search(r'attribute: ([^\n\r]+)', b)
        attr = m_attr.group(1).strip() if m_attr else None
        curves.append((attr, b))
    
    return header, curves, footer

def make_constant_curve_block(attr, val, end_time):
    return f"""      serializedVersion: 2
      m_Curve:
      - serializedVersion: 3
        time: 0
        value: {val:.8f}
        inSlope: 0
        outSlope: 0
        tangentMode: 0
        weightedMode: 0
        inWeight: 0.33333334
        outWeight: 0.33333334
      - serializedVersion: 3
        time: {end_time:.7f}
        value: {val:.8f}
        inSlope: 0
        outSlope: 0
        tangentMode: 0
        weightedMode: 0
        inWeight: 0.33333334
        outWeight: 0.33333334
      m_PreInfinity: 2
      m_PostInfinity: 2
      m_RotationOrder: 4
    attribute: {attr}
    path: 
    classID: 95
    script: {{fileID: 0}}
    flags: 0\n"""

def make_sampled_curve_block(attr, times, values):
    lines = [
        "      serializedVersion: 2",
        "      m_Curve:"
    ]
    n = len(times)
    for i in range(n):
        t = times[i]
        v = values[i]
        if i == 0:
            slope = (values[1] - values[0]) / (times[1] - times[0]) if n > 1 else 0
        elif i == n - 1:
            slope = (values[-1] - values[-2]) / (times[-1] - times[-2]) if n > 1 else 0
        else:
            dt = times[i+1] - times[i-1]
            slope = (values[i+1] - values[i-1]) / dt if dt > 1e-6 else 0
        
        lines.append("      - serializedVersion: 3")
        lines.append(f"        time: {t:.7f}")
        lines.append(f"        value: {v:.8f}")
        lines.append(f"        inSlope: {slope:.8f}")
        lines.append(f"        outSlope: {slope:.8f}")
        lines.append("        tangentMode: 0")
        lines.append("        weightedMode: 0")
        lines.append("        inWeight: 0.33333334")
        lines.append("        outWeight: 0.33333334")
    
    lines.append("      m_PreInfinity: 2")
    lines.append("      m_PostInfinity: 2")
    lines.append("      m_RotationOrder: 4")
    lines.append(f"    attribute: {attr}")
    lines.append("    path: ")
    lines.append("    classID: 95")
    lines.append("    script: {fileID: 0}")
    lines.append("    flags: 0\n")
    return "\n".join(lines)

def process_jump_attack():
    p = 'Assets/Characters/Boss/IgnisTim/Animation/Animation/JumpAttackDI.anim'
    header, curves, footer = parse_anim_full(p)
    print(f'JumpAttackDI loaded: {len(curves)} curves')
    
    # Extract RootQ times & values
    rootQ_data = {}
    for attr, b in curves:
        if attr in ['RootQ.x', 'RootQ.y', 'RootQ.z', 'RootQ.w', 'RootT.x', 'RootT.y', 'RootT.z']:
            times = [float(x) for x in re.findall(r'time: ([\d\.-]+)', b)]
            values = [float(x) for x in re.findall(r'value: ([\d\.-]+)', b)]
            rootQ_data[attr] = (times, values)
    
    end_time = rootQ_data['RootT.z'][0][-1]
    start_tx = rootQ_data['RootT.x'][1][0]
    start_tz = rootQ_data['RootT.z'][1][0]
    
    # Sample at 30 fps (111 frames from 0 to 3.6666667)
    sample_times = np.linspace(0, end_time, int(round(end_time * 30)) + 1)
    qx = np.interp(sample_times, rootQ_data['RootQ.x'][0], rootQ_data['RootQ.x'][1])
    qy = np.interp(sample_times, rootQ_data['RootQ.y'][0], rootQ_data['RootQ.y'][1])
    qz = np.interp(sample_times, rootQ_data['RootQ.z'][0], rootQ_data['RootQ.z'][1])
    qw = np.interp(sample_times, rootQ_data['RootQ.w'][0], rootQ_data['RootQ.w'][1])
    
    new_qx, new_qy, new_qz, new_qw = [], [], [], []
    for i in range(len(sample_times)):
        norm = math.sqrt(qx[i]**2 + qy[i]**2 + qz[i]**2 + qw[i]**2)
        q = (qx[i]/norm, qy[i]/norm, qz[i]/norm, qw[i]/norm)
        _, q_swing = decompose_yaw(q)
        # q_swing has yaw = 0, full pitch & roll preserved
        norm_s = math.sqrt(q_swing[0]**2 + q_swing[1]**2 + q_swing[2]**2 + q_swing[3]**2)
        new_qx.append(q_swing[0]/norm_s)
        new_qy.append(q_swing[1]/norm_s)
        new_qz.append(q_swing[2]/norm_s)
        new_qw.append(q_swing[3]/norm_s)
    
    # Build new curves list
    new_curves = []
    for attr, b in curves:
        if attr == 'RootT.x':
            new_curves.append(make_constant_curve_block('RootT.x', start_tx, end_time))
        elif attr == 'RootT.z':
            new_curves.append(make_constant_curve_block('RootT.z', start_tz, end_time))
        elif attr == 'RootQ.x':
            new_curves.append(make_sampled_curve_block('RootQ.x', sample_times, new_qx))
        elif attr == 'RootQ.y':
            new_curves.append(make_sampled_curve_block('RootQ.y', sample_times, new_qy))
        elif attr == 'RootQ.z':
            new_curves.append(make_sampled_curve_block('RootQ.z', sample_times, new_qz))
        elif attr == 'RootQ.w':
            new_curves.append(make_sampled_curve_block('RootQ.w', sample_times, new_qw))
        else:
            new_curves.append(b)
    
    # Reassemble
    out_text = header + '  - serializedVersion: 2\n    curve:\n'.join([''] + new_curves) + footer
    with open(p, 'w', encoding='utf-8') as f:
        f.write(out_text)
    print('JumpAttackDI.anim updated successfully!')

def process_combo_attack():
    p = 'Assets/Characters/Boss/IgnisTim/Animation/Animation/ComboAttackDI.anim'
    header, curves, footer = parse_anim_full(p)
    print(f'ComboAttackDI loaded: {len(curves)} curves')
    
    rootQ_data = {}
    for attr, b in curves:
        if attr in ['RootQ.x', 'RootQ.y', 'RootQ.z', 'RootQ.w', 'RootT.x', 'RootT.y', 'RootT.z']:
            times = [float(x) for x in re.findall(r'time: ([\d\.-]+)', b)]
            values = [float(x) for x in re.findall(r'value: ([\d\.-]+)', b)]
            rootQ_data[attr] = (times, values)
    
    end_time = rootQ_data['RootT.z'][0][-1]
    start_tx = rootQ_data['RootT.x'][1][0]
    start_tz = rootQ_data['RootT.z'][1][0]
    
    sample_times = np.linspace(0, end_time, int(round(end_time * 30)) + 1)
    qx = np.interp(sample_times, rootQ_data['RootQ.x'][0], rootQ_data['RootQ.x'][1])
    qy = np.interp(sample_times, rootQ_data['RootQ.y'][0], rootQ_data['RootQ.y'][1])
    qz = np.interp(sample_times, rootQ_data['RootQ.z'][0], rootQ_data['RootQ.z'][1])
    qw = np.interp(sample_times, rootQ_data['RootQ.w'][0], rootQ_data['RootQ.w'][1])
    
    # Rotate by -56 degrees around Y axis
    ang_rad = math.radians(-56.0)
    q_delta = (0.0, math.sin(ang_rad/2), 0.0, math.cos(ang_rad/2))
    
    new_qx, new_qy, new_qz, new_qw = [], [], [], []
    for i in range(len(sample_times)):
        norm = math.sqrt(qx[i]**2 + qy[i]**2 + qz[i]**2 + qw[i]**2)
        q = (qx[i]/norm, qy[i]/norm, qz[i]/norm, qw[i]/norm)
        q_rot = quat_mult(q_delta, q)
        norm_r = math.sqrt(q_rot[0]**2 + q_rot[1]**2 + q_rot[2]**2 + q_rot[3]**2)
        new_qx.append(q_rot[0]/norm_r)
        new_qy.append(q_rot[1]/norm_r)
        new_qz.append(q_rot[2]/norm_r)
        new_qw.append(q_rot[3]/norm_r)
    
    new_curves = []
    for attr, b in curves:
        if attr == 'RootT.x':
            new_curves.append(make_constant_curve_block('RootT.x', start_tx, end_time))
        elif attr == 'RootT.z':
            new_curves.append(make_constant_curve_block('RootT.z', start_tz, end_time))
        elif attr == 'RootQ.x':
            new_curves.append(make_sampled_curve_block('RootQ.x', sample_times, new_qx))
        elif attr == 'RootQ.y':
            new_curves.append(make_sampled_curve_block('RootQ.y', sample_times, new_qy))
        elif attr == 'RootQ.z':
            new_curves.append(make_sampled_curve_block('RootQ.z', sample_times, new_qz))
        elif attr == 'RootQ.w':
            new_curves.append(make_sampled_curve_block('RootQ.w', sample_times, new_qw))
        else:
            new_curves.append(b)
    
    out_text = header + '  - serializedVersion: 2\n    curve:\n'.join([''] + new_curves) + footer
    with open(p, 'w', encoding='utf-8') as f:
        f.write(out_text)
    print('ComboAttackDI.anim updated successfully!')

process_jump_attack()
process_combo_attack()
